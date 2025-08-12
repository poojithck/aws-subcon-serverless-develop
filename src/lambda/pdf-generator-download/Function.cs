using Amazon.EventBridge;
using Amazon.Lambda.Core;
using Amazon.S3;
using Amazon.SimpleSystemsManagement;
using Newtonsoft.Json;
using Amazon.Lambda.CloudWatchEvents;
using pdf_generator_common;
using System.Net;
using Newtonsoft.Json.Linq;
using Amazon.S3.Model;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.Json.JsonSerializer))]

namespace pdf_generator_download;

public class Function
{
    IAmazonS3 S3Client { get; set; }
    private PdfGeneratorSystemConfiguration Params;
    public static HttpClient Client;
    private string PdfGeneratorApiKeyValue;
    public Function()
    {
        Client = new HttpClient();        
        S3Client = new AmazonS3Client();
        Params = Utils.GetParametersAsync(new AmazonSimpleSystemsManagementClient()).GetAwaiter().GetResult();
        PdfGeneratorApiKeyValue = Utils.GetApiKeyByIdAsync(new Amazon.APIGateway.AmazonAPIGatewayClient(), Params.PdfGeneratorApiKeyId).GetAwaiter().GetResult();
        //Params = new PdfGeneratorSystemConfiguration { PdfGeneratorUrl = "https://hl2yr7pnpi.execute-api.ap-southeast-2.amazonaws.com/DEV", StoreBucketName = "ss.subconportal-dev" };
    }
    public Function(IAmazonSimpleSystemsManagement ssm, IAmazonS3 s3Client, HttpClient client, Amazon.APIGateway.AmazonAPIGatewayClient gwClient)
    {
        Client = client;
        S3Client = s3Client;
        Params = Utils.GetParametersAsync(ssm).GetAwaiter().GetResult();
        PdfGeneratorApiKeyValue = Utils.GetApiKeyByIdAsync(gwClient, Params.PdfGeneratorApiKeyId).GetAwaiter().GetResult();
    }

    public async Task FunctionHandler(CloudWatchEvent<DocumentGeneratedEvent> evnt, ILambdaContext context)
    {
        await ProcessEventAsync(evnt.Detail, context);
    }

    private async Task ProcessEventAsync(DocumentGeneratedEvent evnt, ILambdaContext context)
    {
        context.Logger.LogInformation($"Processing event {JsonConvert.SerializeObject(evnt)}");

        try
        {
            var url = Params.PdfGeneratorUrl+"/download/" + evnt.RequestId;            
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("x-api-key", PdfGeneratorApiKeyValue);

            context.Logger.LogInformation($"Requesting {request.RequestUri}");
            var response = await Client.SendAsync(request);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                var jsonResponse = await response.Content.ReadAsStringAsync();
                var responseObject = JsonConvert.DeserializeObject<Dictionary<string, string>>(jsonResponse);

                if (responseObject.TryGetValue("PresignedUrl", out var presignedUrl))
                {
                    context.Logger.LogInformation($"Requesting presigned URL {presignedUrl}");
                    var presignedResponseStream = await Client.GetStreamAsync(presignedUrl);
                                                            
                    var metadata = JsonConvert.DeserializeObject<Dictionary<string, JToken>>(evnt.ExtraFields["Metadata"].ToString());
                    var key = $"{metadata["ExportPath"].ToString().TrimEnd('/')}/{evnt.RequestId}.{evnt.FileType}";
                    await S3Client.UploadObjectFromStreamAsync(Params.StoreBucketName, key, presignedResponseStream, null);
                    context.Logger.LogInformation($"Uploaded PDF to S3 bucket {Params.StoreBucketName} with key {key}");


                    var copyRequest = new CopyObjectRequest
                    {
                        SourceBucket = Params.StoreBucketName,
                        SourceKey = key,
                        DestinationBucket = Params.ArtefactsBucketName,
                        DestinationKey = key
                    };

                    await S3Client.CopyObjectAsync(copyRequest);
                    context.Logger.LogInformation($"Uploaded PDF to S3 bucket {Params.ArtefactsBucketName} with key {key}");
                }
                else
                {                    
                    throw new Exception("PresignedUrl not found in the response.");
                }
            }
            else
            {                
                throw new Exception($"Error: Received HTTP {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            context.Logger.LogError($"Error processing event: {ex.Message}");
            throw;
        }
    }
}
