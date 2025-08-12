using Amazon.Lambda.Core;
using Amazon.Lambda.SQSEvents;
using Amazon.Runtime;
using Amazon.StepFunctions;
using Amazon.StepFunctions.Model;
using Newtonsoft.Json;


// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(Amazon.Lambda.Serialization.SystemTextJson.DefaultLambdaJsonSerializer))]

namespace dedup_statemachine_trigger;

public class Function
{
    AmazonStepFunctionsClient StepFunctionsClient { get; set; }
    /// <summary>
    /// Default constructor. This constructor is used by Lambda to construct the instance. When invoked in a Lambda environment
    /// the AWS credentials will come from the IAM role associated with the function and the AWS region will be set to the
    /// region the Lambda function is executed in.
    /// </summary>
    public Function()
    {        
        StepFunctionsClient = new AmazonStepFunctionsClient();
    }

    public Function(AmazonStepFunctionsClient stepFunctionsClient)
    {
        StepFunctionsClient = stepFunctionsClient;
    }


    /// <summary>
    /// This method is called for every Lambda invocation. This method takes in an SQS event object and can be used 
    /// to respond to SQS messages.
    /// </summary>
    /// <param name="evnt">The event for the Lambda function handler to process.</param>
    /// <param name="context">The ILambdaContext that provides methods for logging and describing the Lambda environment.</param>
    /// <returns></returns>
    public async Task FunctionHandler(SQSEvent evnt, ILambdaContext context)
    {
        foreach(var message in evnt.Records)
        {
            try
            {
                DedupStateMachinePayload payload = new();
                payload = JsonConvert.DeserializeObject<DedupStateMachinePayload>(message.Body);
                payload.ReceiptHandle = message.ReceiptHandle;

                context.Logger.LogInformation($"Message received. MessageId: {message.MessageId}, Body: {message.Body}");
                context.Logger.LogInformation($"Starting deduplication lambda: {payload.Bucketname} -- {payload.Prefix}");
                await StartExecution(payload);
                context.Logger.LogInformation($"State machine executed for MessageId: {message.MessageId}");
            }
            catch (Exception ex) {
                context.Logger.LogError($"Unable to execute state machine for MessageId: {message.MessageId}");
                context.Logger.LogError($"Message: {ex.Message}");
            }
        }
    }

    private async Task StartExecution(DedupStateMachinePayload message)
    {
        try
        {
            var executionRequest = new StartExecutionRequest
            {
                StateMachineArn = Environment.GetEnvironmentVariable("StateMachineArn"),
                Input = JsonConvert.SerializeObject(message)
            };

            await StepFunctionsClient.StartExecutionAsync(executionRequest);
        }
        catch (Exception ex) {
            throw;
        }        
    }
}