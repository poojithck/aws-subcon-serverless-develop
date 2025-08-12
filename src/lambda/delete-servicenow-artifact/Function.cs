using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using delete_servicenow_artifact_common;
using Newtonsoft.Json;
using System.Text;


// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace delete_servicenow_artifact;

public class Function
{
    private IAmazonSimpleSystemsManagement ssmClient;
    private SystemConfiguration Params;
    /// <summary>
    /// Default constructor. This constructor is used by Lambda to construct the instance. When invoked in a Lambda environment
    /// the AWS credentials will come from the IAM role associated with the function and the AWS region will be set to the
    /// region the Lambda function is executed in.
    /// </summary>
    public Function()
    {
        ssmClient = new AmazonSimpleSystemsManagementClient();
        var value = ssmClient.GetParameterAsync(new GetParameterRequest
        {
            Name = SSMValues.SSMPath
        }).Result;
        Params = JsonConvert.DeserializeObject<SystemConfiguration>(value.Parameter.Value);
    }


    /// <summary>
    /// This method is called for every Lambda invocation. This method takes in an SQS event object and can be used 
    /// to respond to SQS messages.
    /// </summary>
    /// <param name="evnt"></param>
    /// <param name="context"></param>
    /// <returns></returns>
    public async Task FunctionHandler(SQSEvent evnt, ILambdaContext context)
    {
        foreach(var message in evnt.Records)
        {
            await ProcessMessageAsync(message, context);
        }
    }

    private async Task ProcessMessageAsync(SQSEvent.SQSMessage message, ILambdaContext context)
    {
        context.Logger.LogInformation($"Processed message {message.Body}");
        //get snowurl from ssm parameter store. the value for prod is "https://ssmportal.service-now.com/api/now/attachment/"
        var snowurl = Params.SnowUrl;

        //retrieve the filesysid property from the message
        var filesysid = message.Body;

        //read the username from lambda env 
        var username = Params.SnowUsername;
        var password = Params.SnowPassword;

        

        //append the filesysid to the snowurl and make delete REST call
        //put everything in try catch block
        try
        {
            var url = snowurl + filesysid;
            context.Logger.LogInformation($"snow url {url}");
            var client = new HttpClient();
            var request = new HttpRequestMessage(HttpMethod.Delete, url);

            //add username and password to the request
            var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}"));
            request.Headers.Add("Authorization", $"Basic {auth}");            
            var response = await client.SendAsync(request);    
            context.Logger.LogInformation($"Response {await response.Content.ReadAsStringAsync()}");

            //check for the response status code
            if (response.IsSuccessStatusCode)
            {
                context.Logger.LogInformation($"Successfully deleted the artifact {filesysid}");
            }
            else
            {
                context.Logger.LogInformation($"Failed to delete the artifact {filesysid}");
            }
        }
        catch (Exception ex)
        {
            context.Logger.LogLine($"Error: {ex.Message}");
        }
        


        // TODO: Do interesting work based on the new message
        await Task.CompletedTask;
    }
}