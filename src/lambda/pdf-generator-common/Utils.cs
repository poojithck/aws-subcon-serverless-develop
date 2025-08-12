using Amazon.SimpleSystemsManagement.Model;
using Amazon.SimpleSystemsManagement;
using Newtonsoft.Json;
using Amazon.Runtime;
using Amazon.APIGateway;
using Amazon.APIGateway.Model;

namespace pdf_generator_common
{
    public static class Utils
    {
        public static async Task<PdfGeneratorSystemConfiguration> GetParametersAsync(IAmazonSimpleSystemsManagement SsmClient)
        {
            try
            {
                Console.WriteLine($"SSMValues.SSMPath : {SSMValues.SSMPath}");
                var value = await SsmClient.GetParameterAsync(new GetParameterRequest
                {
                    Name = SSMValues.SSMPath
                });
                return JsonConvert.DeserializeObject<PdfGeneratorSystemConfiguration>(value.Parameter.Value);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"********** Function Initializer Exception **********");
                Console.WriteLine($"Function: Exception Message : {ex.Message}");
                Console.WriteLine($"Function: Exception Message : {ex.StackTrace}");
                throw ex;
            }
        }

        public static async Task<string> GetApiKeyByIdAsync(AmazonAPIGatewayClient client, string apiKeyId)
        {
            try
            {
                var response = await client.GetApiKeyAsync(new GetApiKeyRequest
                {
                    ApiKey = apiKeyId,
                    IncludeValue = true
                });
                return response.Value;                
            }
            catch (Exception ex)
            {
                Console.WriteLine($"********** Function Initializer Exception **********");
                Console.WriteLine($"Function: Exception Message : {ex.Message}");
                Console.WriteLine($"Function: Exception Message : {ex.StackTrace}");
                throw ex;
            }
        }

        public static SessionAWSCredentials GetSessionCredentials()
        {
            string AWS_ACCESS_KEY_ID = "";
            string AWS_SECRET_ACCESS_KEY = "";
            string AWS_SESSION_TOKEN = "";
            return new SessionAWSCredentials(AWS_ACCESS_KEY_ID, AWS_SECRET_ACCESS_KEY, AWS_SESSION_TOKEN);
        }
    }
}
