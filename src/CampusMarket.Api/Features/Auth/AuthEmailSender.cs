using System.Net.Http.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using CampusMarket.Api.Common;
using Microsoft.Extensions.Options;

namespace CampusMarket.Api.Features.Auth;

public sealed class AuthEmailOptions
{
    public const string SectionName = "AuthEmail";

    public string ApiKey { get; set; } = "";
    public string SenderEmail { get; set; } = "";
    public string SenderName { get; set; } = "CampusMarket";
    public string FrontendBaseUrl { get; set; } = "http://localhost:5173";
}

public interface IAuthEmailSender
{
    bool IsConfigured { get; }

    Task<Result> SendEmailConfirmationAsync(
        string email,
        string token,
        string? returnTo,
        CancellationToken cancellationToken);

    Task<Result> SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken);
}

public sealed class BrevoAuthEmailSender : IAuthEmailSender
{
    private const string SendEmailEndpoint = "v3/smtp/email";
    private readonly HttpClient _httpClient;
    private readonly AuthEmailOptions _options;
    private readonly ILogger<BrevoAuthEmailSender> _logger;
    private readonly IWebHostEnvironment _environment;

    public BrevoAuthEmailSender(
        HttpClient httpClient,
        IOptions<AuthEmailOptions> options,
        ILogger<BrevoAuthEmailSender> logger,
        IWebHostEnvironment environment)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
        _environment = environment;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_options.ApiKey)
        && System.Net.Mail.MailAddress.TryCreate(_options.SenderEmail, out _)
        && IsValidFrontendUrl(_options.FrontendBaseUrl);

    public Task<Result> SendEmailConfirmationAsync(
        string email,
        string token,
        string? returnTo,
        CancellationToken cancellationToken)
    {
        var link = BuildLink("confirm-email", email, token, returnTo);
        return SendAsync(
            email,
            "Confirm your CampusMarket email",
            "Confirm your email",
            link,
            cancellationToken);
    }

    public Task<Result> SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken)
    {
        var link = BuildLink("recover-password", email, token, null);
        return SendAsync(
            email,
            "Reset your CampusMarket password",
            "Reset your password",
            link,
            cancellationToken);
    }

    private async Task<Result> SendAsync(
        string recipient,
        string subject,
        string action,
        string link,
        CancellationToken cancellationToken)
    {
        if (!IsConfigured)
            return EmailDeliveryUnavailable();

        using var request = new HttpRequestMessage(HttpMethod.Post, SendEmailEndpoint);
        request.Headers.TryAddWithoutValidation("api-key", _options.ApiKey);
        request.Content = JsonContent.Create(new BrevoEmailRequest(
            new BrevoSender(_options.SenderName, _options.SenderEmail),
            [new BrevoRecipient(recipient)],
            subject,
            $"<p>Use the link below to {action.ToLowerInvariant()}.</p>" +
            $"<p><a href=\"{HtmlEncoder.Default.Encode(link)}\">{action}</a></p>" +
            "<p>If you did not request this, you can ignore this email.</p>"));

        try
        {
            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
                string? providerCode = null;
                string? providerMessage = null;

                try
                {
                    using var document = JsonDocument.Parse(responseContent);
                    if (document.RootElement.TryGetProperty("code", out var codeElement))
                        providerCode = codeElement.GetString();
                    if (document.RootElement.TryGetProperty("message", out var messageElement))
                        providerMessage = messageElement.GetString();
                }
                catch (JsonException exception)
                {
                    _logger.LogWarning(
                        exception,
                        "Brevo returned a non-JSON error response with status code {StatusCode}.",
                        (int)response.StatusCode);
                }

                _logger.LogError(
                    "Brevo rejected an authentication email with status code {StatusCode}, provider code {ProviderCode}, and message {ProviderMessage}.",
                    (int)response.StatusCode,
                    providerCode,
                    providerMessage);
                return EmailDeliveryFailed();
            }

            return Result.Success();
        }
        catch (HttpRequestException exception)
        {
            _logger.LogError(exception, "The Brevo email API could not be reached.");
            return EmailDeliveryFailed();
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogError(exception, "The Brevo email API request timed out.");
            return EmailDeliveryFailed();
        }
    }

    private string BuildLink(string route, string email, string token, string? returnTo)
    {
        var link = $"{_options.FrontendBaseUrl.TrimEnd('/')}/#/{route}" +
                   $"?email={Uri.EscapeDataString(email)}&token={Uri.EscapeDataString(token)}";
        return string.IsNullOrWhiteSpace(returnTo)
            ? link
            : $"{link}&returnTo={Uri.EscapeDataString(returnTo)}";
    }

    private bool IsValidFrontendUrl(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            return false;

        return uri.Scheme == Uri.UriSchemeHttps
               || (_environment.IsDevelopment() && uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback);
    }

    private static Result EmailDeliveryUnavailable()
        => Result.Failure(Error.Unavailable(
            "Auth.EmailDeliveryUnavailable",
            "Email delivery is not configured. Add the Brevo API key and a verified sender."));

    private static Result EmailDeliveryFailed()
        => Result.Failure(Error.Unavailable(
            "Auth.EmailDeliveryFailed",
            "The email could not be sent. Check the Brevo settings and try again."));

    private sealed record BrevoEmailRequest(
        [property: JsonPropertyName("sender")] BrevoSender Sender,
        [property: JsonPropertyName("to")] IReadOnlyList<BrevoRecipient> To,
        [property: JsonPropertyName("subject")] string Subject,
        [property: JsonPropertyName("htmlContent")] string HtmlContent);

    private sealed record BrevoSender(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("email")] string Email);

    private sealed record BrevoRecipient(
        [property: JsonPropertyName("email")] string Email);
}
