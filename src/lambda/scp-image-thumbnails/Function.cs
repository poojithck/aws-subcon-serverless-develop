using Amazon.Lambda.Core;
using Amazon.Lambda.S3Events;
using Amazon.S3;
using Amazon.S3.Model;
using System.Net;
using Amazon;
using Amazon.Runtime;
using Microsoft.Extensions.Configuration;
using SkiaSharp;
using PhotoSauce.MagicScaler;
using PhotoSauce.NativeCodecs.Giflib;
using PhotoSauce.NativeCodecs.Libjpeg;
using PhotoSauce.NativeCodecs.Libjxl;
using PhotoSauce.NativeCodecs.Libpng;
using PhotoSauce.NativeCodecs.Libwebp;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace scp_image_thumbnails;

public class Function
{
    IAmazonS3 S3Client { get; set; }
    private const int ThumbnailWidth = 160;
    private const int ThumbnailHeight = 160;
    private const string DestinationBucket = "ss.subconportal-";

    

    /// <summary>
    /// Default constructor. This constructor is used by Lambda to construct the instance. When invoked in a Lambda environment
    /// the AWS credentials will come from the IAM role associated with the function and the AWS region will be set to the
    /// region the Lambda function is executed in.
    /// </summary>
    public Function()
    {
        S3Client = new AmazonS3Client();
        CodecManager.Configure(codec =>
        {
            codec.UseLibpng();
            codec.UseLibjpeg();
            codec.UseGiflib();
            codec.UseLibjxl();
            codec.UseLibwebp();
        });
    }

    /// <summary>
    /// Constructs an instance with a preconfigured S3 client. This can be used for testing outside of the Lambda environment.
    /// </summary>
    /// <param name="s3Client"></param>
    public Function(IAmazonS3 s3Client)
    {
        this.S3Client = s3Client;
        CodecManager.Configure(codec =>
        {
            codec.UseLibpng();
            codec.UseLibjpeg();
            codec.UseGiflib();
            codec.UseLibjxl();
            codec.UseLibwebp();
        });
    }

    /// <summary>
    /// This method is called for every Lambda invocation. This method takes in an S3 event object and can be used 
    /// to respond to S3 notifications.
    /// </summary>
    /// <param name="evnt"></param>
    /// <param name="context"></param>
    /// <returns></returns>
    public async Task FunctionHandler(S3Event evnt, ILambdaContext context)
    {
        var env = Environment.GetEnvironmentVariable("ENV");
        context.Logger.LogInformation("Started processing");
        var eventRecords = evnt.Records ?? new List<S3Event.S3EventNotificationRecord>();

        foreach (var record in eventRecords)
        {
            var s3Event = record.S3;
            var sourceBucket = s3Event.Bucket.Name;
            var sourceKey = s3Event.Object.Key;

            if (s3Event == null)
            {
                continue;
            }
            if (sourceKey.Contains("Thumbnails/"))
            {
                context.Logger.LogInformation($"Ignoring thumbnail - {sourceKey}");
                return;
            }
            try
            {
                
                context.Logger.LogInformation($"{s3Event.Bucket.Name}, {s3Event.Object.Key}");

                string encodedObjectKey = WebUtility.UrlEncode(s3Event.Object.Key);

                var fileExt = "";

                if (MimeTypes.Get.ContainsKey(Path.GetExtension(s3Event.Object.Key.ToLower())))
                    fileExt = MimeTypes.Get[Path.GetExtension(s3Event.Object.Key).ToLower()];
                else 
                    fileExt = "application/octet-stream";
                if(fileExt.StartsWith("image/"))
                {
                    GetObjectRequest request = new GetObjectRequest()
                    {
                        BucketName = sourceBucket,
                        Key =  WebUtility.UrlDecode(s3Event.Object.Key)
                    };
                    var response = await this.S3Client.GetObjectAsync(request);
                    context.Logger.LogInformation($"Got the response - {response.BucketName}---{response.Key}");

                    using (var imageStream = response.ResponseStream)
                    {
                        MemoryStream thumbnailStream = ResizeImage(imageStream);

                        await this.S3Client.PutObjectAsync(new PutObjectRequest
                        {
                            BucketName = $"{DestinationBucket}{env}",
                            Key = $"Thumbnails/{WebUtility.UrlDecode(sourceKey)}",
                            ContentType = fileExt,
                            InputStream = thumbnailStream
                        });
                        context.Logger.LogInformation($"Thumbnail created - {DestinationBucket}{env}---Thumbnails/{sourceKey}");
                    }
                }
                else
                {
                    context.Logger.LogInformation($"{s3Event.Bucket.Name}, {s3Event.Object.Key} is not an image");
                }
                


            }
            catch (Exception e)
            {
                context.Logger.LogError($"Error getting object {s3Event.Object.Key} from bucket {s3Event.Bucket.Name}. Make sure they exist and your bucket is in the same region as this function.");
                context.Logger.LogError(e.Message);
                context.Logger.LogError(e.StackTrace);
                throw;
            }
        }
    }

    public static MemoryStream ResizeImage(Stream stream)
    {
        var inputStream = new MemoryStream();
        var outStream = new MemoryStream();

        stream.CopyTo(inputStream);
        inputStream.Position = 0;

        var settings = new ProcessImageSettings()
        {
            HybridMode = HybridScaleMode.Turbo,
            Height = ThumbnailHeight,
            Width = ThumbnailWidth, 
        };
            
        MagicImageProcessor.ProcessImage(inputStream, outStream, settings);

        return outStream;
    }
}

public static class MimeTypes
{
    public static Dictionary<string, string> Get = new Dictionary<string, string>
        {
            {".txt", "text/plain"},
            {".pdf", "application/pdf"},
            {".zip", "application/x-zip-compressed"},
            {".doc", "application/vnd.ms-word"},
            {".docx", "application/vnd.openxmlformats-officedocument.wordprocessingml.document"},
            {".gif", "image/gif" },
            {".png", "image/png"},
            {".jpg", "image/jpeg"},
            {".jpeg", "image/jpeg"},
            {".msg", "application/vnd.ms-outlook" },
            {".xls", "application/vnd.ms-excel" },
            {".xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" }
        };
}