using System.Collections.Concurrent;
using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Auth;

namespace CampusMarket.IntegrationTests;

internal sealed class TestAuthEmailSender : IAuthEmailSender
{
    private readonly ConcurrentDictionary<string, string> _confirmationTokens = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, string> _passwordResetTokens = new(StringComparer.OrdinalIgnoreCase);

    public TestAuthEmailSender(bool isConfigured = true) => IsConfigured = isConfigured;

    public bool IsConfigured { get; }

    public string GetConfirmationToken(string email)
        => _confirmationTokens.TryGetValue(email, out var token)
            ? token
            : throw new InvalidOperationException("No confirmation email was recorded for this address.");

    public string GetPasswordResetToken(string email)
        => _passwordResetTokens.TryGetValue(email, out var token)
            ? token
            : throw new InvalidOperationException("No password-reset email was recorded for this address.");

    public Task<Result> SendEmailConfirmationAsync(
        string email,
        string token,
        string? returnTo,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _confirmationTokens[email] = token;
        return Task.FromResult(Result.Success());
    }

    public Task<Result> SendPasswordResetAsync(string email, string token, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _passwordResetTokens[email] = token;
        return Task.FromResult(Result.Success());
    }
}
