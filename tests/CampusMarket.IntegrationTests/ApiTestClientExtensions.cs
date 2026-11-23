using System.Net.Http.Json;
using CampusMarket.Api.Features.Auth;

namespace CampusMarket.IntegrationTests;

internal static class ApiTestClientExtensions
{
    public static Task<HttpResponseMessage> PostAsJsonWithCsrfAsync(
        this HttpClient client,
        string requestUri,
        object? value,
        CancellationToken cancellationToken = default)
        => SendJsonWithCsrfAsync(client, HttpMethod.Post, requestUri, value, cancellationToken);

    public static Task<HttpResponseMessage> PutAsJsonWithCsrfAsync(
        this HttpClient client,
        string requestUri,
        object? value,
        CancellationToken cancellationToken = default)
        => SendJsonWithCsrfAsync(client, HttpMethod.Put, requestUri, value, cancellationToken);

    public static async Task<HttpResponseMessage> DeleteWithCsrfAsync(
        this HttpClient client,
        string requestUri,
        CancellationToken cancellationToken = default)
        => await SendJsonWithCsrfAsync(client, HttpMethod.Delete, requestUri, null, cancellationToken);

    private static async Task<HttpResponseMessage> SendJsonWithCsrfAsync(
        HttpClient client,
        HttpMethod method,
        string requestUri,
        object? value,
        CancellationToken cancellationToken)
    {
        using var tokenResponse = await client.GetAsync("/api/v1/auth/csrf", cancellationToken);
        tokenResponse.EnsureSuccessStatusCode();
        var token = await tokenResponse.Content.ReadFromJsonAsync<CsrfTokenResponse>(cancellationToken);
        if (token is null || string.IsNullOrWhiteSpace(token.RequestToken))
            throw new InvalidOperationException("The API did not return an anti-forgery request token.");

        using var request = new HttpRequestMessage(method, requestUri);
        request.Headers.Add("X-CSRF-TOKEN", token.RequestToken);
        if (value is not null)
            request.Content = JsonContent.Create(value);

        return await client.SendAsync(request, cancellationToken);
    }
}
