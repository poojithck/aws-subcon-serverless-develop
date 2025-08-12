using Amazon.Lambda.CloudWatchEvents;
using Amazon.Lambda.Core;
using Amazon.S3;
using Amazon.SimpleSystemsManagement;
using Amazon.SimpleSystemsManagement.Model;
using Moq;
using Moq.Protected;
using Newtonsoft.Json.Linq;
using pdf_generator_common;
using System.Collections;
using System.Net;
using System.Text;
using Xunit;

namespace pdf_generator_download.Tests;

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
    public async Task FunctionHandler_ProcessesEventSuccessfully()
    {
        // Arrange
        var evnt = new CloudWatchEvent<DocumentGeneratedEvent>
        {
            Detail = new DocumentGeneratedEvent
            {
                RequestId = "12345",
                FileType = "pdf",
                ExtraFields = new Dictionary<string, JToken> { { "Metadata", JToken.Parse(@"{ ""ExportPath"" : ""path/to/export"", ""S3ObjectField"":""[x,y,z]"" }") } }
            }
        };

        var httpResponseMessage = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("{\"PresignedUrl\":\"https://presignedurl.com\"}", Encoding.UTF8, "application/json")
        };

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                  ItExpr.Is<HttpRequestMessage>(req => req.RequestUri.ToString() == "https://presignedurl.com"),
                  ItExpr.IsAny<CancellationToken>())
              .ReturnsAsync(new HttpResponseMessage
              {
                  StatusCode = HttpStatusCode.OK,
                  Content = new StreamContent(new MemoryStream(Encoding.UTF8.GetBytes("PDF content")))
              });

        _mockS3Client.Setup(s3 => s3.UploadObjectFromStreamAsync(
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<Stream>(),
            It.IsAny<IDictionary<string, object>>(),
            It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _function.FunctionHandler(evnt, _mockContext.Object);

        // Assert
        _mockLambdaLogger.Verify(logger => logger.LogInformation(It.Is<string>(s => s.Contains("Uploaded PDF to S3 bucket"))), Times.Once);
    }

    [Fact]
    public async Task FunctionHandler_ThrowsException_WhenPresignedUrlNotFound()
    {
        // Arrange
        var evnt = new CloudWatchEvent<DocumentGeneratedEvent>
        {
            Detail = new DocumentGeneratedEvent
            {
                RequestId = "12345",
                FileType = "pdf",
                ExtraFields = new Dictionary<string, JToken> { { "ExportPath", "path/to/export" } }
            }
        };

        var httpResponseMessage = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.OK,
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        // Act & Assert
        await Assert.ThrowsAsync<Exception>(() => _function.FunctionHandler(evnt, _mockContext.Object));
        _mockLambdaLogger.Verify(logger => logger.LogError(It.Is<string>(s => s.Contains("PresignedUrl not found in the response."))), Times.Once);
    }

    [Fact]
    public async Task FunctionHandler_ThrowsException_WhenHttpRequestFails()
    {
        // Arrange
        var evnt = new CloudWatchEvent<DocumentGeneratedEvent>
        {
            Detail = new DocumentGeneratedEvent
            {
                RequestId = "12345",
                FileType = "pdf",
                ExtraFields = new Dictionary<string, JToken> { { "ExportPath", "path/to/export" } }
            }
        };

        var httpResponseMessage = new HttpResponseMessage
        {
            StatusCode = HttpStatusCode.BadRequest
        };

        _mockHttpHandler.Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(httpResponseMessage);

        // Act & Assert
        await Assert.ThrowsAsync<Exception>(() => _function.FunctionHandler(evnt, _mockContext.Object));
        _mockLambdaLogger.Verify(logger => logger.LogError(It.Is<string>(s => s.Contains("Error: Received HTTP BadRequest"))), Times.Once);
    }
}
