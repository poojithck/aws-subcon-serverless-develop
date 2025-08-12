using System.Collections.Generic;
using System.Net;
using System.Text;
using Amazon.EventBridge;
using Amazon.EventBridge.Model;
using Amazon.Lambda.Core;
using Amazon.Lambda.S3Events;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Util;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Amazon.SQS;
using Amazon.SQS.Model;
using delete_servicenow_artifact_common;
using Newtonsoft.Json;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace delete_servicenow_artifact_s3_checker;

public class Function
{
    IAmazonS3 S3Client { get; set; }
    IAmazonEventBridge EventBridgeClient { get; set; }

    private IAmazonSQS sqsClient;
    private IAmazonSimpleSystemsManagement ssmClient;
    private SystemConfiguration Params;


    /// <summary>
    /// Default constructor. This constructor is used by Lambda to construct the instance. When invoked in a Lambda environment
    /// the AWS credentials will come from the IAM role associated with the function and the AWS region will be set to the
    /// region the Lambda function is executed in.
    /// </summary>
    public Function()
    {        
        S3Client = new AmazonS3Client();
        EventBridgeClient = new AmazonEventBridgeClient();
        SetParameters();
    }

    /// <summary>
    /// Constructs an instance with a preconfigured S3 client. This can be used for testing outside of the Lambda environment.
    /// </summary>
    /// <param name="s3Client">The service client to access Amazon S3.</param>
    public Function(IAmazonS3 s3Client, IAmazonEventBridge eventBridgeClient)
    {
        this.S3Client = s3Client;
        EventBridgeClient = eventBridgeClient;
        SetParameters();
    }


    public void SetParameters()
    {
        try
        {
            ssmClient = new AmazonSimpleSystemsManagementClient();
            var value = ssmClient.GetParameterAsync(new GetParameterRequest
            {
                Name = SSMValues.SSMPath
            }).Result;
            Params = JsonConvert.DeserializeObject<SystemConfiguration>(value.Parameter.Value);

            sqsClient = new AmazonSQSClient();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"********** Function Initializer Exception **********");
            Console.WriteLine($"Function: Exception Message : {ex.Message}");
            Console.WriteLine($"Function: Exception Message : {ex.StackTrace}");
            throw ex;
        }
    }

    /// <summary>
    /// This method is called for every Lambda invocation. This method takes in an S3 event object and can be used 
    /// to respond to S3 notifications.
    /// </summary>
    /// <param name="evnt">The event for the Lambda function handler to process.</param>
    /// <param name="context">The ILambdaContext that provides methods for logging and describing the Lambda environment.</param>
    /// <returns></returns>
    public async Task FunctionHandler(S3Event evnt, ILambdaContext context)
    {
        var eventRecords = evnt.Records ?? new List<S3Event.S3EventNotificationRecord>();
        foreach (var record in eventRecords)
        {
            var s3Event = record.S3;
            if (s3Event == null)
            {
                continue;
            }
            var decodedKey = WebUtility.UrlDecode(s3Event.Object.Key);

            try
            {
                context.Logger.LogInformation($"Received file {s3Event.Bucket.Name} -- {decodedKey}");

                await using var inputStream = await S3Client.GetObjectStreamAsync(s3Event.Bucket.Name, decodedKey,
                    new Dictionary<string, object>());

                await ProcessFile(s3Event, context, inputStream);

                var destinationKey = "Success" + '/' + DateTime.Now.ToString("yyyy-MM") + '/' + Path.GetFileName(decodedKey);
                await S3Client.CopyObjectAsync(new CopyObjectRequest
                {
                    SourceBucket = s3Event.Bucket.Name,
                    DestinationBucket = s3Event.Bucket.Name,
                    SourceKey = decodedKey,
                    DestinationKey = destinationKey
                });

                await S3Client.DeleteObjectAsync(new DeleteObjectRequest
                {
                    BucketName = s3Event.Bucket.Name,
                    Key = decodedKey,
                });

                context.Logger.LogInformation($"Moved file to {s3Event.Bucket.Name} -- {destinationKey}");

            }
            catch (Exception e)
            {
                context.Logger.LogError($"Error getting object {decodedKey} from bucket {s3Event.Bucket.Name}. Make sure they exist and your bucket is in the same region as this function.");
                context.Logger.LogError(e.Message);
                context.Logger.LogError(e.StackTrace);
                throw;
            }
        }
    }
    public async Task ProcessFile(S3Event.S3Entity s3Event, ILambdaContext context, Stream inputStream)
    {
        context.Logger.LogInformation("Started processing");

        using (StreamReader reader = new StreamReader(inputStream, bufferSize: 65536))
        {
            string line;
            try
            {
                //Expected CSV format: unmam_u_content_type,unmam_sys_created_on,unmam_sys_updated_on,unmam_u_work_activity.u_service_order,unmam_u_work_activity,unmam_u_task,unmam_u_attachment,unmam_u_attachment.table_sys_id,unmam_u_id,unmam_sys_id,unmam_u_source,unmam_u_image
                string header = reader.ReadLine();
                if (header == null)
                {
                    throw new Exception("The input file is empty.");
                }

                if (header.Trim().Replace("\"", "") != "unmam_u_content_type,unmam_sys_created_on,unmam_sys_updated_on,unmam_u_work_activity.u_service_order,unmam_u_work_activity,unmam_u_task,unmam_u_attachment,unmam_u_attachment.table_sys_id,unmam_u_id,unmam_sys_id,unmam_u_source,unmam_u_image")
                    throw new Exception("Invalid file format");

                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Split(',').All(s => s == String.Empty))
                        continue;
                    var (FileKey, ArtefactId) = ProcessRow(line);
                    if (await ArtifactExistsInS3Async(s3Event, context, FileKey))
                    {
                        await SendToDeletionQueue(context, ArtefactId);
                    }
                    else
                    {
                        await TriggerArtefactDownload(context, ArtefactId, FileKey);
                    }
                }
            }
            catch (Exception ex)
            {
                context.Logger.LogError($"Error occurred: {ex.Message}");
                throw ex;
            }
        }
        context.Logger.LogInformation("File processing completed.");
    }

    private async Task<bool> ArtifactExistsInS3Async(S3Event.S3Entity s3Event, ILambdaContext context, string FileKey)
    {
        try
        {
            var response = await S3Client.GetObjectMetadataAsync(new GetObjectMetadataRequest
            {
                BucketName = Params.ArtefactsBucketName,
                Key = FileKey
            });

            context.Logger.LogInformation($"{FileKey} exists in bucket {Params.ArtefactsBucketName}");
            return true;
        }

        catch (AmazonS3Exception ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                context.Logger.LogInformation($"Could not find {FileKey} in bucket {Params.ArtefactsBucketName}");
                return false;
            }

            context.Logger.LogError(ex.Message);
            context.Logger.LogError(ex.StackTrace);
            throw;
        }
    }

    private static (string FileKey, string ArtefactId) ProcessRow(string line)
    {
        var charsToTrim = new[] { ' ', '"' };
        var values = line.Split(',').Select(x => x.Trim(charsToTrim)).ToList();

        StringBuilder FileKey = new StringBuilder();
        FileKey.Append(values[3]);
        FileKey.Append('/' + values[3]);
        if (!string.IsNullOrEmpty(values[5].Trim()))
        {
            FileKey.Append('/' + values[5]);
        }
        FileKey.Append('/' + values[6]);

        var artefactId = values[11].Split('.')[0];

        return (FileKey.ToString(), artefactId);
    }

    private async Task SendToDeletionQueue(ILambdaContext context, string artefactId)
    {
        try
        {
            context.Logger.LogInformation($"Sending {artefactId} to deletion Queue");

            var sendMessageRequest = new SendMessageRequest();
            sendMessageRequest.MessageBody = artefactId;
            sendMessageRequest.QueueUrl = Params.DeletionQueueUrl;

            var sqsResponse = await sqsClient.SendMessageAsync(sendMessageRequest);

            context.Logger.LogLine($"Sent MessageId {sqsResponse.MessageId} to queue {Params.DeletionQueueUrl}");
        }
        catch (Exception ex)
        {
            context.Logger.LogError("*************ERROR:SendToDeletionQueue*************");
            context.Logger.LogError(ex.Message);
            context.Logger.LogError(ex.StackTrace);
            throw;
        }
    }

    private async Task TriggerArtefactDownload(ILambdaContext context, string artefactId, string fileKey)
    {
        try
        {
            context.Logger.LogInformation($"Sending artefactId: {artefactId}, S3key: {fileKey} to EventBus");

            var response = await EventBridgeClient.PutEventsAsync(
                    new PutEventsRequest()
                    {
                        Entries = new List<PutEventsRequestEntry>()
                        {
                            new PutEventsRequestEntry()
                            {
                                Source = EventBridgeValues.DownloadEventSource,
                                Detail = JsonConvert.SerializeObject(new TriggerDownloadArtefactEvent(artefactId, fileKey)),
                                DetailType = EventBridgeValues.DownloadEventDetailType
                            }
                        }
                    });

            if (response.HttpStatusCode == HttpStatusCode.OK)
                context.Logger.LogLine($"EventId {response.Entries[0].EventId} sent to EventBus");
            else
            {
                context.Logger.LogLine($"ERROR sending EventId {response.Entries[0].EventId} to EventBus");
                context.Logger.LogLine($"Message: {response.Entries[0].ErrorMessage}");
            }

        }
        catch (Exception ex)
        {
            context.Logger.LogError("*************ERROR:TriggerArtefactDownload*************");
            context.Logger.LogError(ex.Message);
            context.Logger.LogError(ex.StackTrace);
            throw;
        }
    }
}