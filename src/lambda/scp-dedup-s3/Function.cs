using Amazon.Lambda.Core;
using Amazon.S3;
using Amazon.S3.Model;


// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace scp_dedup_s3;

public class Function
{
    IAmazonS3 S3Client { get; set; }


    /// <summary>
    /// Default constructor. This constructor is used by Lambda to construct the instance. When invoked in a Lambda environment
    /// the AWS credentials will come from the IAM role associated with the function and the AWS region will be set to the
    /// region the Lambda function is executed in.
    /// </summary>
    public Function()
    {
        S3Client = new AmazonS3Client();
    }

    /// <summary>
    /// Constructs an instance with a preconfigured S3 client. This can be used for testing outside of the Lambda environment.
    /// </summary>
    /// <param name="s3Client"></param>
    public Function(IAmazonS3 s3Client)
    {
        this.S3Client = s3Client;
    }

    /// <summary>
    /// This method is called for every Lambda invocation. This method takes in an S3 event object and can be used 
    /// to respond to S3 notifications.
    /// </summary>
    /// <param name="evnt"></param>
    /// <param name="context"></param>
    /// <returns></returns>
    public async Task FunctionHandler(S3Param s3Param, ILambdaContext context)
    {
        var env = Environment.GetEnvironmentVariable("ENV");
        context.Logger.LogInformation("Started processing");
        try
        {
            //consturct the S3 ListObjects Request 
            var request = new ListObjectsV2Request
            {
                BucketName = s3Param.BucketName,
                Prefix = s3Param.Prefix
            };

            //Print the request


            Console.WriteLine("--------------------------------------");
            Console.WriteLine($"Listing the contents of {request}:");
            Console.WriteLine("--------------------------------------");

            var response = await this.S3Client.ListObjectsV2Async(request);

            //logic to loop the objects and delete the duplicate objects with same etag


            var seenETags = new HashSet<string>();

            foreach (var obj in response.S3Objects)
            {
                if (seenETags.Contains(obj.ETag))
                {
                    // Delete the duplicate object
                    var deleteRequest = new DeleteObjectRequest
                    {
                        BucketName = s3Param.BucketName,
                        Key = obj.Key
                    };
                    Console.WriteLine("Deleting the duplicate object with key : ", obj.Key);
                    await this.S3Client.DeleteObjectAsync(deleteRequest);
                }
                else
                {
                    // Add the ETag to the set of seen ETags
                    seenETags.Add(obj.ETag);

                    // Log the object key
                    context.Logger.LogInformation($"Object Key: {obj.Key}");
                }
            }
        }
        catch (Exception e)
        {
            throw;
        }
    }
}


public class S3Param
{
    public string BucketName { get; set; }
    public string Prefix { get; set; }
}

