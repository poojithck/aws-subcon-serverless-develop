using Amazon.Lambda.Core;
using Amazon.Lambda.S3Events;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.S3.Util;
using System;
using System.Net;
using Amazon;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using delete_servicenow_artifact_common;
using Newtonsoft.Json;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace delete_servicenow_artifact_input_file_splitter;

public class Function
{
    IAmazonS3 S3Client { get; set; }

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
        SetParameters();
    }

    /// <summary>
    /// Constructs an instance with a preconfigured S3 client. This can be used for testing outside of the Lambda environment.
    /// </summary>
    /// <param name="s3Client">The service client to access Amazon S3.</param>
    public Function(IAmazonS3 s3Client)
    {
        this.S3Client = s3Client;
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

                await SplitFile(s3Event, context, inputStream);

                var destinationKey = Path.Combine("Archive", DateTime.Now.ToString("yyyy-MM"), Path.GetFileName(decodedKey));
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
    public async Task SplitFile(S3Event.S3Entity s3Event, ILambdaContext context, Stream inputStream)
    {
        context.Logger.LogInformation("Started splitting");

        using (StreamReader reader = new StreamReader(inputStream, bufferSize: 65536))
        {
            int fileCounter = 1;
            string line;
            var recordList = new List<string>(Params.RecordCount);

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
                    recordList.Add(line);

                    if (recordList.Count == Params.RecordCount)
                    {
                        await WriteChunkFile(s3Event, context, header, recordList, fileCounter);
                        fileCounter++;
                        recordList.Clear();
                    }
                }

                if (recordList.Count > 0)
                {
                    await WriteChunkFile(s3Event, context, header, recordList, fileCounter);
                }
            }
            catch (Exception ex)
            {
                context.Logger.LogError($"Error occurred: {ex.Message}");
                throw ex;
            }
        }
        context.Logger.LogInformation("File splitting completed.");
    }

    private async Task WriteChunkFile(S3Event.S3Entity s3Event, ILambdaContext context, string header, List<string> recordList, int fileCounter)
    {
        string chunkFileKey = Path.Combine("Processing", $"{Path.GetFileNameWithoutExtension(WebUtility.UrlDecode(s3Event.Object.Key))}_Part{fileCounter}{Path.GetExtension(s3Event.Object.Key)}");

        await using MemoryStream outputStream = new MemoryStream();
        await using StreamWriter writer = new StreamWriter(outputStream, bufferSize: 65536);


        await writer.WriteLineAsync(header);
        foreach (var record in recordList)
        {
            await writer.WriteLineAsync(record);
        }

        await writer.FlushAsync();

        await S3Client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = s3Event.Bucket.Name,
            Key = chunkFileKey,
            InputStream = outputStream
        });

        context.Logger.LogInformation($"Chunk file created with {recordList.Count} records. {Params.InputBucketName} -- {chunkFileKey}");
    }
}