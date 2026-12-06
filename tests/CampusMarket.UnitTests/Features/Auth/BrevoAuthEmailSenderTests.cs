using System.Net;
using System.Text.Json;
using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace CampusMarket.UnitTests.Features.Auth;

public sealed class BrevoAuthEmailSenderTests
{
    [Fact]
    public async Task Given_ValidConfirmationEmail_When_SendingToBrevo_Then_SendsEncodedConfirmationLink()
    {
        HttpMethod? method = null;
        Uri? requestUri = null;
        string? apiKey = null;
        string? requestBody = null;

        using var client = CreateClient(new StubHttpMessageHandler(async (request, cancellationToken) =>
        {
            method = request.Method;
            requestUri = request.RequestUri;
            apiKey = request.Headers.GetValues("api-key").Single();
            requestBody = await request.Content!.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Created);
        }));
        var sender = CreateSender(client);

        var result = await sender.SendEmailConfirmationAsync(
            "member+test@example.edu",
            "token+/&value",
            "/flyer",
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(HttpMethod.Post, method);
        Assert.Equal(new Uri("https://api.brevo.com/v3/smtp/email"), requestUri);
        Assert.Equal("test-api-key", apiKey);

        using var document = JsonDocument.Parse(requestBody!);
        var message = document.RootElement;
        Assert.Equal("CampusMarket", message.GetProperty("sender").GetProperty("name").GetString());
        Assert.Equal("noreply@example.edu", message.GetProperty("sender").GetProperty("email").GetString());
        Assert.Equal("member+test@example.edu", message.GetProperty("to")[0].GetProperty("email").GetString());
        var htmlContent = message.GetProperty("htmlContent").GetString();
        Assert.Contains("token%2B%2F%26value", htmlContent);
        Assert.Contains("&amp;returnTo=%2Fflyer", htmlContent);
        Assert.False(message.TryGetProperty("textContent", out _));
    }

    [Fact]
    public async Task Given_BrevoRejectsRequest_When_SendingPasswordReset_Then_ReturnsDeliveryFailure()
    {
        using var client = CreateClient(new StubHttpMessageHandler(
            (_, _) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized))));
        var sender = CreateSender(client);

        var result = await sender.SendPasswordResetAsync(
            "member@example.edu",
            "reset-token",
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryFailed");
        Assert.DoesNotContain("Unauthorized", result.Error!.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Given_BrevoReturnsNonJsonError_When_SendingPasswordReset_Then_ReturnsDeliveryFailure()
    {
        using var client = CreateClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("invalid provider response")
            })));
        var sender = CreateSender(client);

        var result = await sender.SendPasswordResetAsync(
            "member@example.edu",
            "reset-token",
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryFailed");
    }

    [Fact]
    public async Task Given_BrevoReturnsJsonError_When_SendingPasswordReset_Then_ReturnsDeliveryFailure()
    {
        using var client = CreateClient(new StubHttpMessageHandler((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
            {
                Content = new StringContent("{\"code\":\"invalid_parameter\",\"message\":\"Rejected\"}")
            })));
        var sender = CreateSender(client);

        var result = await sender.SendPasswordResetAsync(
            "member@example.edu",
            "reset-token",
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryFailed");
    }

    [Fact]
    public async Task Given_BrevoRequestThrowsHttpException_When_SendingPasswordReset_Then_ReturnsDeliveryFailure()
    {
        using var client = CreateClient(new StubHttpMessageHandler(
            (_, _) => Task.FromException<HttpResponseMessage>(new HttpRequestException())));
        var sender = CreateSender(client);

        var result = await sender.SendPasswordResetAsync(
            "member@example.edu",
            "reset-token",
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryFailed");
    }

    [Fact]
    public async Task Given_BrevoRequestTimesOut_When_SendingPasswordReset_Then_ReturnsDeliveryFailure()
    {
        using var client = CreateClient(new StubHttpMessageHandler(
            (_, _) => Task.FromException<HttpResponseMessage>(new OperationCanceledException())));
        var sender = CreateSender(client);

        var result = await sender.SendPasswordResetAsync(
            "member@example.edu",
            "reset-token",
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryFailed");
    }

    [Theory]
    [InlineData("", "noreply@example.edu", "https://campusmarket.example", "Production")]
    [InlineData("test-api-key", "not-an-email", "https://campusmarket.example", "Production")]
    [InlineData("test-api-key", "noreply@example.edu", "not-a-url", "Production")]
    [InlineData("test-api-key", "noreply@example.edu", "http://localhost:5173", "Production")]
    [InlineData("test-api-key", "noreply@example.edu", "http://campusmarket.example", "Development")]
    public async Task Given_InvalidConfiguration_When_SendingPasswordReset_Then_ReturnsUnavailableWithoutCallingBrevo(
        string apiKey,
        string senderEmail,
        string frontendBaseUrl,
        string environmentName)
    {
        var requestSent = false;
        using var client = CreateClient(new StubHttpMessageHandler((_, _) =>
        {
            requestSent = true;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created));
        }));
        var sender = CreateSender(client, apiKey, senderEmail, frontendBaseUrl, environmentName);

        var result = await sender.SendPasswordResetAsync(
            "member@example.edu",
            "reset-token",
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryUnavailable");
        Assert.False(requestSent);
    }

    private static HttpClient CreateClient(HttpMessageHandler handler)
        => new(handler)
        {
            BaseAddress = new Uri("https://api.brevo.com/")
        };

    private static BrevoAuthEmailSender CreateSender(
        HttpClient client,
        string apiKey = "test-api-key",
        string senderEmail = "noreply@example.edu",
        string frontendBaseUrl = "https://campusmarket.example",
        string environmentName = "Production")
    {
        var options = new AuthEmailOptions
        {
            ApiKey = apiKey,
            SenderEmail = senderEmail,
            SenderName = "CampusMarket",
            FrontendBaseUrl = frontendBaseUrl
        };

        return new BrevoAuthEmailSender(
            client,
            Options.Create(options),
            NullLogger<BrevoAuthEmailSender>.Instance,
            new TestWebHostEnvironment(environmentName));
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> sendAsync) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
            => sendAsync(request, cancellationToken);
    }

    private sealed class TestWebHostEnvironment(string environmentName) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "CampusMarket.UnitTests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = "";
        public string EnvironmentName { get; set; } = environmentName;
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
