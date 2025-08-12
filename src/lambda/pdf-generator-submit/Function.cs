using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.SimpleSystemsManagement;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using pdf_generator_common;
using System.Net;
using System.Text;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using System.Collections.Concurrent;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace pdf_generator_submit;

public class Function
{
    private readonly IAmazonS3 S3Client;
    PdfGeneratorSystemConfiguration Params;
    public static HttpClient Client;
    private string PdfGeneratorApiKeyValue;
    private readonly int _resizeWidth = 500;
    private readonly int _resizeHeight = 0;
    private readonly int _quality = 75;
    private static readonly ConcurrentDictionary<string, string> _memoryCache = new();
    public Function()
    {
        Client = new HttpClient();
        S3Client = new AmazonS3Client();
        Params = Utils.GetParametersAsync(new AmazonSimpleSystemsManagementClient()).GetAwaiter().GetResult();
        PdfGeneratorApiKeyValue = Utils.GetApiKeyByIdAsync(new Amazon.APIGateway.AmazonAPIGatewayClient(), Params.PdfGeneratorApiKeyId).GetAwaiter().GetResult();
    }

    public Function(IAmazonSimpleSystemsManagement ssmClient, IAmazonS3 s3Client, HttpClient client, Amazon.APIGateway.AmazonAPIGatewayClient gwClient)
    {
        Client = client;
        S3Client = s3Client;
        Params = Utils.GetParametersAsync(ssmClient).GetAwaiter().GetResult();
        PdfGeneratorApiKeyValue = Utils.GetApiKeyByIdAsync(gwClient, Params.PdfGeneratorApiKeyId).GetAwaiter().GetResult();
    }
    public async Task<APIGatewayProxyResponse> FunctionHandler(APIGatewayProxyRequest request, ILambdaContext context)
    {
        try
        {
            return await ProcessEventAsync(request, context);
        }
        catch (Exception e)
        {
            context.Logger.LogLine($"Error: {e.Message}");
            return new APIGatewayProxyResponse
            {
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Body = e.Message,
                Headers = new Dictionary<string, string> { { "Content-Type", "application/json" } }
            };
        }
    }
    private async Task<APIGatewayProxyResponse> ProcessEventAsync(APIGatewayProxyRequest req, ILambdaContext context)
    {
        context.Logger.LogInformation($"Processing event {JsonConvert.SerializeObject(req)}");

        try
        {
            req.Body = await AdjustPayloadAsync(req.Body, context);            
            var url = Params.PdfGeneratorUrl + "/generatepdf";            
            var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(req.Body, Encoding.UTF8, "application/json")
            };
            request.Headers.Add("x-api-key", PdfGeneratorApiKeyValue);

            context.Logger.LogInformation($"Requesting {request.RequestUri}");
            var response = await Client.SendAsync(request);
            var jsonResponse = await response.Content.ReadAsStringAsync();
            var responseObject = JsonConvert.DeserializeObject<Dictionary<string, JToken>>(jsonResponse);

            if (response.StatusCode == HttpStatusCode.OK)
            {
                if (responseObject.ContainsKey("RequestId"))
                {
                    context.Logger.LogInformation($"RequestId: {responseObject["RequestId"]}");
                    return new APIGatewayProxyResponse
                    {
                        StatusCode = (int)HttpStatusCode.OK,
                        Body = JsonConvert.SerializeObject(new { RequestId = responseObject["RequestId"] }),
                        Headers = new Dictionary<string, string> { { "Content-Type", "application/json" } }
                    };
                }
                else
                {
                    throw new ApiException(HttpStatusCode.BadRequest, "RequestId not found in the response.");
                }
            }
            else
            {
                throw new ApiException(response.StatusCode, $"Failed to generate PDF. Status code: {response.StatusCode}, Content: {JsonConvert.SerializeObject(responseObject)}");
            }
        }
        catch (ApiException ex)
        {
            context.Logger.LogError($"Error processing event: {ex.Message}");
            return new APIGatewayProxyResponse
            {
                StatusCode = (int)ex.StatusCode,
                Body = ex.Message,
                Headers = new Dictionary<string, string> { { "Content-Type", "application/json" } }
            };
        }
        catch (Exception ex)
        {
            context.Logger.LogError($"Error processing event: {ex.Message}");
            return new APIGatewayProxyResponse
            {
                StatusCode = (int)HttpStatusCode.InternalServerError,
                Body = ex.Message,
                Headers = new Dictionary<string, string> { { "Content-Type", "application/json" } }
            };
        }
    }
    private async Task<string> AdjustPayloadAsync(string Payload, ILambdaContext context)
    {
        var payloadObj = JsonConvert.DeserializeObject<GeneratePdfRequest>(Payload);
        payloadObj = await GetPresignedUrlsAsync(payloadObj, context);

        //"works_note": "Trader Partner Name = Service Stream" => "trader_partner_name": "Service Stream"
        if (payloadObj.Payload.ContainsKey("works_note"))
        {
            var workNotes = payloadObj.Payload["works_note"].ToString();
            var keyValue = workNotes.Split('=');
            if (keyValue.Length == 2)
            {
                payloadObj.Payload["trader_partner_name"] = keyValue[1].Trim();
            }
        }

        return JsonConvert.SerializeObject(payloadObj);
    }
    private async Task<GeneratePdfRequest> GetPresignedUrlsAsync(GeneratePdfRequest payloadObj, ILambdaContext context)
    {        
        var metadata = payloadObj.ExtraFields["Metadata"];
        var exportPath = metadata["ExportPath"].ToString();
        var s3ObjectFields = metadata["S3ObjectField"].ToObject<string[]>();

        foreach (var field in s3ObjectFields)
        {
            if (payloadObj.Payload.ContainsKey(field))
            {
                var base64 = await GetResizedImageBase64Async(exportPath+payloadObj.Payload[field].ToString(), context);
                payloadObj.Payload[field] = base64;
            }
        }

        return payloadObj;
    }
    private async Task<string> GeneratePresignedUrlAsync(string Key)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = Params.ArtefactsBucketName,
            Key = Key,
            Expires = DateTime.Now.AddHours(2) // Changed from AddMinutes(10) to AddHours(2)
        };
        return await S3Client.GetPreSignedURLAsync(request);
    }
    public async Task<string> GetResizedImageBase64Async(string key, ILambdaContext context)
    {
        string cacheKey = $"document-cache/{key}";

        if (_memoryCache.TryGetValue(cacheKey, out var cachedBase64))
        {
            context.Logger.LogInformation($"Object {key} found in memory cache");
            return cachedBase64;
        }
        try
        {
            await S3Client.GetObjectMetadataAsync(Params.ArtefactsBucketName, cacheKey);
            context.Logger.LogInformation($"Object {key} found on S3 cache");
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            context.Logger.LogInformation($"Object {key} NOT found in cache");
            // Original image download
            var originalObj = await S3Client.GetObjectAsync(new GetObjectRequest
            {
                BucketName = Params.ArtefactsBucketName,
                Key = key
            });

            using var originalStream = new MemoryStream();
            await originalObj.ResponseStream.CopyToAsync(originalStream);
            originalStream.Position = 0;

            // Get image format
            var imageInfo = await Image.IdentifyAsync(originalStream);
            var format = imageInfo?.Metadata.DecodedImageFormat;
            originalStream.Position = 0;

            // Resize
            context.Logger.LogInformation($"Resizing {key}");
            using var image = await Image.LoadAsync(originalStream);
            image.Mutate(x =>
            {
                int targetHeight = _resizeHeight > 0 ? _resizeHeight : image.Height * _resizeWidth / image.Width;
                x.Resize(_resizeWidth, targetHeight);
            });

            var encoder = format?.Name?.ToLower() switch
            {
                "jpeg" or "jpg" => new JpegEncoder { Quality = _quality } as IImageEncoder,
                "png" => new PngEncoder(),
                _ => new JpegEncoder { Quality = _quality }
            };

            using var resizedStream = new MemoryStream();
            await image.SaveAsync(resizedStream, encoder);
            resizedStream.Position = 0;

            // Upload resized image to S3
            context.Logger.LogInformation($"Storing resized object {key} on S3 cache");
            await S3Client.PutObjectAsync(new PutObjectRequest
            {
                BucketName = Params.ArtefactsBucketName,
                Key = cacheKey,
                InputStream = resizedStream
            });
        }

        context.Logger.LogInformation($"Getting presigned URL for {key}");
        var presUrl = await GeneratePresignedUrlAsync(cacheKey);
        _memoryCache[cacheKey] = presUrl;

        return presUrl;
    }
}
