namespace CampusMarket.Api.Features.Auth;

/// <summary>Credentials and public profile fields submitted to create an account.</summary>
public sealed record RegisterRequest(string? Name, string? Email, string? Password, string? ReturnTo = null);

/// <summary>Email and password submitted to create an authenticated session.</summary>
public sealed record LoginRequest(string? Email, string? Password);

/// <summary>Email and Identity token submitted to confirm an account.</summary>
public sealed record ConfirmEmailRequest(string? Email, string? Token);

/// <summary>Email used to request a password-reset token.</summary>
public sealed record ForgotPasswordRequest(string? Email);

/// <summary>Email address and optional safe return route for resending confirmation.</summary>
public sealed record ResendConfirmationRequest(string? Email, string? ReturnTo = null);

/// <summary>Email, password-reset token, and replacement password.</summary>
public sealed record ResetPasswordRequest(string? Email, string? Token, string? NewPassword);

/// <summary>Response returned after registering an account.</summary>
public sealed record RegisterResponse(
    Guid Id,
    string Email,
    bool EmailConfirmationRequired);

/// <summary>Response returned for email confirmation and password-reset requests.</summary>
public sealed record EmailFlowResponse(string Message);

/// <summary>The authenticated member profile returned by GET /api/v1/auth/me.</summary>
public sealed record CurrentMemberResponse(Guid Id, string Name, string Email, bool EmailConfirmed);

/// <summary>Anti-forgery request token required for state-changing API requests.</summary>
public sealed record CsrfTokenResponse(string RequestToken);
