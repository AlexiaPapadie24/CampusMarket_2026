using CampusMarket.Api.Common;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Http.HttpResults;

namespace CampusMarket.Api.Features.Auth;

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.For("/auth"))
            .WithTags("Authentication")
            .AddEndpointFilter<AntiforgeryEndpointFilter>();

        group.MapGet("csrf", GetCsrfTokenAsync)
            .AllowAnonymous()
            .WithName("GetAuthCsrfToken")
            .WithSummary("Issue an anti-forgery token")
            .WithDescription("Returns the request token required in X-CSRF-TOKEN for state-changing API calls.")
            .Produces<CsrfTokenResponse>();

        group.MapPost("register", RegisterAsync)
            .AllowAnonymous()
            .RequireRateLimiting("auth-write")
            .WithName("RegisterMember")
            .WithSummary("Register a member account")
            .Produces<RegisterResponse>(StatusCodes.Status201Created)
            .Produces<ErrorPayload>(StatusCodes.Status400BadRequest)
            .Produces<ErrorPayload>(StatusCodes.Status409Conflict)
            .Produces<ErrorPayload>(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("confirm-email", ConfirmEmailAsync)
            .AllowAnonymous()
            .RequireRateLimiting("auth-write")
            .WithName("ConfirmMemberEmail")
            .WithSummary("Confirm a member email address and start a session")
            .Produces<CurrentMemberResponse>()
            .Produces<ErrorPayload>(StatusCodes.Status400BadRequest);

        group.MapPost("resend-confirmation", ResendConfirmationAsync)
            .AllowAnonymous()
            .RequireRateLimiting("auth-write")
            .WithName("ResendMemberEmailConfirmation")
            .WithSummary("Resend email confirmation instructions")
            .Produces<EmailFlowResponse>()
            .Produces<ErrorPayload>(StatusCodes.Status400BadRequest)
            .Produces<ErrorPayload>(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("login", LoginAsync)
            .AllowAnonymous()
            .RequireRateLimiting("auth-write")
            .WithName("LoginMember")
            .WithSummary("Sign in a member")
            .Produces<CurrentMemberResponse>()
            .Produces<ErrorPayload>(StatusCodes.Status401Unauthorized)
            .Produces<ErrorPayload>(StatusCodes.Status429TooManyRequests);

        group.MapPost("logout", LogoutAsync)
            .RequireAuthorization()
            .RequireRateLimiting("auth-write")
            .WithName("LogoutMember")
            .WithSummary("Sign out the current member")
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ErrorPayload>(StatusCodes.Status400BadRequest);

        group.MapGet("me", GetCurrentMemberAsync)
            .RequireAuthorization()
            .WithName("GetCurrentMember")
            .WithSummary("Get the current member profile")
            .Produces<CurrentMemberResponse>()
            .Produces<ErrorPayload>(StatusCodes.Status401Unauthorized);

        group.MapPost("forgot-password", ForgotPasswordAsync)
            .AllowAnonymous()
            .RequireRateLimiting("auth-write")
            .WithName("RequestPasswordReset")
            .WithSummary("Request a password-reset token")
            .Produces<EmailFlowResponse>()
            .Produces<ErrorPayload>(StatusCodes.Status400BadRequest)
            .Produces<ErrorPayload>(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("reset-password", ResetPasswordAsync)
            .AllowAnonymous()
            .RequireRateLimiting("auth-write")
            .WithName("ResetMemberPassword")
            .WithSummary("Set a new password using a reset token")
            .Produces<EmailFlowResponse>()
            .Produces<ErrorPayload>(StatusCodes.Status400BadRequest);

        return app;
    }

    private static Ok<CsrfTokenResponse> GetCsrfTokenAsync(
        HttpContext context,
        IAntiforgery antiforgery,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        context.Response.Headers.CacheControl = "no-store";
        var tokens = antiforgery.GetAndStoreTokens(context);
        return TypedResults.Ok(new CsrfTokenResponse(tokens.RequestToken!));
    }

    private static async Task<IResult> RegisterAsync(
        RegisterRequest request,
        IAuthenticationService authentication,
        CancellationToken cancellationToken)
    {
        var result = await authentication.RegisterAsync(request, cancellationToken);
        return result.IsSuccess
            ? TypedResults.Created(ApiRoutes.For($"/members/{result.Value.Id}"), result.Value)
            : result.Error!.ToHttpResult();
    }

    private static async Task<IResult> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        IAuthenticationService authentication,
        CancellationToken cancellationToken)
    {
        var result = await authentication.ConfirmEmailAsync(request, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToHttpResult();
    }

    private static async Task<IResult> ResendConfirmationAsync(
        ResendConfirmationRequest request,
        IAuthenticationService authentication,
        CancellationToken cancellationToken)
    {
        var result = await authentication.ResendConfirmationAsync(request, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToHttpResult();
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        IAuthenticationService authentication,
        CancellationToken cancellationToken)
    {
        var result = await authentication.LoginAsync(request, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToHttpResult();
    }

    private static async Task<IResult> LogoutAsync(
        IAuthenticationService authentication,
        CancellationToken cancellationToken)
    {
        var result = await authentication.LogoutAsync(cancellationToken);
        return result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToHttpResult();
    }

    private static async Task<IResult> GetCurrentMemberAsync(
        HttpContext context,
        IAuthenticationService authentication,
        CancellationToken cancellationToken)
    {
        var result = await authentication.GetCurrentMemberAsync(context.User, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToHttpResult();
    }

    private static async Task<IResult> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        IAuthenticationService authentication,
        CancellationToken cancellationToken)
    {
        var result = await authentication.ForgotPasswordAsync(request, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToHttpResult();
    }

    private static async Task<IResult> ResetPasswordAsync(
        ResetPasswordRequest request,
        IAuthenticationService authentication,
        CancellationToken cancellationToken)
    {
        var result = await authentication.ResetPasswordAsync(request, cancellationToken);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToHttpResult();
    }
}
