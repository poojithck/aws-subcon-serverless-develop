using Amazon.Lambda.Core;
using Amazon.EventBridge;
using Amazon.EventBridge.Model;
using Amazon.Lambda.CloudWatchEvents;
using delete_servicenow_artifact_common;
using System.Text;
using Newtonsoft.Json;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.SQS.Model;
using Amazon.SQS;
using Amazon.Runtime;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace delete_servicenow_artifact_downloader;

public class Function
{
    IAmazonS3 S3Client { get; set; }
    IAmazonEventBridge EventBridgeClient { get; set; }
    private IAmazonSimpleSystemsManagement ssmClient;
    private IAmazonSQS SqsClient;
    private SystemConfiguration Params;
    
    public Function()
    {
        S3Client = new AmazonS3Client();
        EventBridgeClient = new AmazonEventBridgeClient();
        ssmClient = new AmazonSimpleSystemsManagementClient();
        SqsClient = new AmazonSQSClient();
        SetParameters();
    }

    /// <summary>
    /// Constructs an instance with a preconfigured S3 client. This can be used for testing outside of the Lambda environment.
    /// </summary>
    /// <param name="s3Client">The service client to access Amazon S3.</param>
    public Function(IAmazonEventBridge eventBridgeClient, IAmazonSimpleSystemsManagement ssm, IAmazonS3 s3Client, IAmazonSQS sqsClient)
    {
        S3Client = s3Client;
        ssmClient = ssm;
        SqsClient= sqsClient;
        EventBridgeClient = eventBridgeClient;
        SetParameters();
    }

    public void SetParameters()
    {
        try
        {            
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
    /// A simple function that takes a string and does a ToUpper
    /// </summary>
    /// <param name="input">The event for the Lambda function handler to process.</param>
    /// <param name="context">The ILambdaContext that provides methods for logging and describing the Lambda environment.</param>
    /// <returns></returns>
    public async Task FunctionHandler(CloudWatchEvent<TriggerDownloadArtefactEvent> evnt, ILambdaContext context)
    {
        await ProcessEventAsync(evnt, context);
    }

    private async Task ProcessEventAsync(CloudWatchEvent<TriggerDownloadArtefactEvent> evnt, ILambdaContext context)
    {
        context.Logger.LogInformation($"Processing event {JsonConvert.SerializeObject(evnt)}");
               
        try
        {            
            Stream stream = await GetFileStreamFromServiceNow(context, evnt.Detail.ArtefactId);
            var IsDownloaded = await SaveStreamToS3(context, stream, evnt.Detail.S3Key);
            if (IsDownloaded)
                await SendToDeletionQueue(context, evnt.Detail.ArtefactId);            
        }        
        catch (Exception ex)
        {
            context.Logger.LogError($"Error: {ex.Message}");
        }
        await Task.CompletedTask;
    }

    private async Task<Stream> GetFileStreamFromServiceNow(ILambdaContext context, string filesysid)
    {
        //get snowurl from ssm parameter store. the value for prod is "https://ssmportal.service-now.com/api/now/attachment/"
        var snowurl = Params.SnowUrl;
        var username = Params.SnowUsername;
        var password = Params.SnowPassword;

        try
        {
            var url = snowurl + filesysid + "/file";
            context.Logger.LogInformation($"snow url {url}");
            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Get, url);

            var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
            client.DefaultRequestHeaders.Add("Authorization", $"Basic {auth}");
            context.Logger.LogInformation($"Requesting {request.RequestUri}");
            return await client.GetStreamAsync(request.RequestUri);
        }
        catch (HttpRequestException ex)
        {
            if (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                context.Logger.LogError($"Object not found on ServiceNow. Filesysid: {filesysid}");                
                context.Logger.LogError(ex.Message);                
            }
            throw;
        }
        catch (Exception ex)
        {
            context.Logger.LogError("*************ERROR:GetFileStreamFromServiceNow*************");
            context.Logger.LogError(ex.Message);
            context.Logger.LogError(ex.StackTrace);
            throw;
        }
    }


    private async Task<bool> SaveStreamToS3(ILambdaContext context, Stream stream, string s3Key)
    {
        try {
            await using MemoryStream outputStream = new MemoryStream();
            await using StreamWriter writer = new StreamWriter(outputStream);
            await stream.CopyToAsync(outputStream);

            await S3Client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = Params.ArtefactsBucketName,
                Key = s3Key,
                InputStream = outputStream
            });
            context.Logger.LogInformation($"Successfully saved the artifact to {Params.ArtefactsBucketName} -- {s3Key}");
            return true;
        }
        catch (Exception ex)
        {
            context.Logger.LogError("*************ERROR:SaveStreamToS3*************");
            context.Logger.LogError(ex.Message);
            context.Logger.LogError(ex.StackTrace);
            return false;
            throw;
        }
    }

    private async Task SendToDeletionQueue(ILambdaContext context, string artefactId)
    {
        try
        {
            context.Logger.LogInformation($"Sending {artefactId} to deletion Queue");

            var sendMessageRequest = new SendMessageRequest();
            sendMessageRequest.MessageBody = artefactId;
            sendMessageRequest.QueueUrl = Params.DeletionQueueUrl;

            var sqsResponse = await SqsClient.SendMessageAsync(sendMessageRequest);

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
}
