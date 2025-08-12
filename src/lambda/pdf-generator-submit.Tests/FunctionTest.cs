using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Amazon.S3;
using Amazon.S3.Model;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Moq;
using Moq.Protected;
using Newtonsoft.Json;
using System.Net;
using System.Text;
using Xunit;

namespace pdf_generator_submit.Tests;

public class FunctionTest
{
    private readonly Mock<IAmazonSimpleSystemsManagement> _mockSsmClient;
    private readonly Mock<IAmazonS3> _mockS3Client;
    private readonly Mock<ILambdaContext> _mockContext;
    private readonly Mock<ILambdaLogger> _mockLambdaLogger;
    private readonly Mock<HttpMessageHandler> _mockHttpHandler;
    private readonly HttpClient _httpClient;
    private readonly Function _function;

    public FunctionTest()
    {
        _mockSsmClient = new Mock<IAmazonSimpleSystemsManagement>();
        _mockS3Client = new Mock<IAmazonS3>();
        _mockContext = new Mock<ILambdaContext>();
        _mockLambdaLogger = new Mock<ILambdaLogger>();
        _mockHttpHandler = new Mock<HttpMessageHandler>();

        var parameterResponse = new GetParameterResponse
        {
            Parameter = new Parameter { Value = "{\"PdfGeneratorUrl\":\"https://mockurl.com\",\"StoreBucketName \":\"mock-bucket\"}" }
        };
        _mockSsmClient.Setup(client => client.GetParameterAsync(It.IsAny<GetParameterRequest>(), default)).ReturnsAsync(parameterResponse);
        _mockContext.Setup(context => context.Logger).Returns(_mockLambdaLogger.Object);
        
        _httpClient = new HttpClient(_mockHttpHandler.Object);
        _function = new Function(_mockSsmClient.Object, _mockS3Client.Object, _httpClient);
    }

    [Fact]
    public async Task FunctionHandler_ReturnsOkResponse_WhenRequestIsValid()
    {
        // Arrange
        var mockApiResponse = new { RequestId = "12345" };
        var responseContent = new StringContent(JsonConvert.SerializeObject(mockApiResponse), Encoding.UTF8, "application/json");

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = responseContent
            });

        var request = new APIGatewayProxyRequest { 
            Body = @"
            {    ""TemplateId"":""1"",
                    ""Payload"": {
                        ""firstname"":""name"",
                        ""lastname"":""lastname"",
                        ""time"":""12:00""
                        },
                    ""Metadata"": {
                        ""ExportPath"": ""test/test"",
                        ""S3ObjectField"": [""x"",""y""]
                    }
            }"
        };
        _mockS3Client.Setup(client => client.GetPreSignedURLAsync(It.IsAny<GetPreSignedUrlRequest>())).ReturnsAsync("presignedUrl");

        // Act
        var response = await _function.FunctionHandler(request, _mockContext.Object);

        // Assert
        Assert.Equal((int)HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("RequestId", response.Body);
    }

    [Fact]
    public async Task FunctionHandler_ReturnsInternalServerError_WhenExceptionIsThrown()
    {
        // Arrange
        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ThrowsAsync(new Exception("Unexpected error"));

        var request = new APIGatewayProxyRequest { Body = "{\"Payload\": {\"field\": \"value\"}, \"Metadata\": {\"ExportPath\": \"path/\", \"S3ObjectField\": [\"x\",\"y\"]}}" };
        _mockS3Client.Setup(client => client.GetPreSignedURLAsync(It.IsAny<GetPreSignedUrlRequest>())).ReturnsAsync("presignedUrl");

        // Act
        var response = await _function.FunctionHandler(request, _mockContext.Object);

        // Assert
        Assert.Equal((int)HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Unexpected error", response.Body);
    }
    [Fact]
    public async Task FunctionHandler_ShouldReturnBadRequest_WhenRequestIdIsMissing()
    {
        // Arrange: Mock API response without RequestId
        var mockApiResponse = new { };
        var responseContent = new StringContent(JsonConvert.SerializeObject(mockApiResponse), Encoding.UTF8, "application/json");

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content = responseContent
            });

        var request = new APIGatewayProxyRequest { Body = "{\"Payload\": {\"field\": \"value\"}, \"Metadata\": {\"ExportPath\": \"path/\", \"S3ObjectField\": [\"x\",\"y\"]}}" };
        _mockS3Client.Setup(client => client.GetPreSignedURLAsync(It.IsAny<GetPreSignedUrlRequest>())).ReturnsAsync("presignedUrl");

        // Act
        var response = await _function.FunctionHandler(request, _mockContext.Object);

        // Assert
        Assert.Equal((int)HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("RequestId not found", response.Body);
    }

    [Fact]
    public async Task FunctionHandler_ShouldReturnInternalServerError_WhenHttpRequestFails()
    {
        // Arrange: Simulate an API failure
        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>()
            )
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.InternalServerError,
                Content = new StringContent("{\"error\": \"Something went wrong\"}")
            });

        var request = new APIGatewayProxyRequest { Body = "{\"Payload\": {\"field\": \"value\"}, \"Metadata\": {\"ExportPath\": \"path/\", \"S3ObjectField\": [\"x\",\"y\"]}}" };
        _mockS3Client.Setup(client => client.GetPreSignedURLAsync(It.IsAny<GetPreSignedUrlRequest>())).ReturnsAsync("presignedUrl");

        // Act
        var response = await _function.FunctionHandler(request, _mockContext.Object);

        // Assert
        Assert.Equal((int)HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Contains("Failed to generate PDF", response.Body);
    }
}
