using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.ValueObjects;
using CampusMarket.Api.Infrastructure;
using CampusMarket.Api.Infrastructure.Ef;
using CampusMarket.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CampusMarket.Api.Features.Auth;

public interface IAuthenticationService
{
    Task<Result<RegisterResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);
    Task<Result<CurrentMemberResponse>> ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken);
    Task<Result<EmailFlowResponse>> ResendConfirmationAsync(ResendConfirmationRequest request, CancellationToken cancellationToken);
    Task<Result<CurrentMemberResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken);
    Task<Result> LogoutAsync(CancellationToken cancellationToken);
    Task<Result<CurrentMemberResponse>> GetCurrentMemberAsync(ClaimsPrincipal principal, CancellationToken cancellationToken);
    Task<Result<EmailFlowResponse>> ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);
    Task<Result<EmailFlowResponse>> ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}

public sealed class AuthenticationService : IAuthenticationService
{
    private const string InvalidCredentialsCode = "Auth.InvalidCredentials";
    private const string GenericEmailFlowMessage = "If an account exists for that email, instructions have been sent.";

    private readonly UserManager<CampusMarketIdentityUser> _users;
    private readonly SignInManager<CampusMarketIdentityUser> _signInManager;
    private readonly IMemberRepository _members;
    private readonly IUnitOfWork _unitOfWork;
    private readonly AppDbContext _database;
    private readonly IAuthEmailSender _emailSender;

    public AuthenticationService(
        UserManager<CampusMarketIdentityUser> users,
        SignInManager<CampusMarketIdentityUser> signInManager,
        IMemberRepository members,
        IUnitOfWork unitOfWork,
        AppDbContext database,
        IAuthEmailSender emailSender)
    {
        _users = users;
        _signInManager = signInManager;
        _members = members;
        _unitOfWork = unitOfWork;
        _database = database;
        _emailSender = emailSender;
    }

    public async Task<Result<RegisterResponse>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var memberResult = Member.Create(request.Name, request.Email);
        if (!memberResult.IsSuccess)
            return Result<RegisterResponse>.Failure(memberResult.Error!);

        if (string.IsNullOrWhiteSpace(request.Password))
            return Result<RegisterResponse>.Failure(Error.Validation("Password is required.", "Auth.PasswordRequired"));

        if (!CanDeliverEmail())
            return Result<RegisterResponse>.Failure(EmailDeliveryUnavailable());

        var member = memberResult.Value;
        var user = new CampusMarketIdentityUser
        {
            Id = member.Id,
            Email = member.Email.Value,
            UserName = member.Email.Value
        };

        await using var transaction = await _database.Database.BeginTransactionAsync(cancellationToken);

        var created = await _users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return Result<RegisterResponse>.Failure(MapIdentityErrors(created, "Auth.RegistrationInvalid"));

        var addedMember = await _members.AddAsync(member, cancellationToken);
        if (!addedMember.IsSuccess)
            return Result<RegisterResponse>.Failure(addedMember.Error!);

        var saved = await _unitOfWork.SaveChangesAsync(cancellationToken);
        if (!saved.IsSuccess)
            return Result<RegisterResponse>.Failure(saved.Error!);

        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        await transaction.CommitAsync(cancellationToken);

        var delivery = await _emailSender.SendEmailConfirmationAsync(
            user.Email!,
            token,
            NormalizeReturnTo(request.ReturnTo),
            cancellationToken);
        if (!delivery.IsSuccess)
            return Result<RegisterResponse>.Failure(delivery.Error!);

        return Result<RegisterResponse>.Success(
            new RegisterResponse(user.Id, user.Email!, true));
    }

    public async Task<Result<CurrentMemberResponse>> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        if (!email.IsSuccess)
            return Result<CurrentMemberResponse>.Failure(email.Error!);

        if (string.IsNullOrWhiteSpace(request.Token))
            return Result<CurrentMemberResponse>.Failure(Error.Validation(
                "Confirmation token is required.",
                "Auth.ConfirmationTokenRequired"));

        var user = await _users.FindByEmailAsync(email.Value.Value);
        if (user is null)
            return InvalidConfirmationToken<CurrentMemberResponse>();

        var confirmed = await _users.ConfirmEmailAsync(user, request.Token);
        if (!confirmed.Succeeded)
            return InvalidConfirmationToken<CurrentMemberResponse>();

        var member = await _members.GetByIdAsync(user.Id, cancellationToken);
        if (!member.IsSuccess)
            return Result<CurrentMemberResponse>.Failure(Error.Unavailable(
                "Auth.MemberProfileMissing",
                "The account profile could not be loaded."));

        await _signInManager.SignInAsync(user, isPersistent: false);
        return Result<CurrentMemberResponse>.Success(ToResponse(user, member.Value));
    }

    public async Task<Result<EmailFlowResponse>> ResendConfirmationAsync(
        ResendConfirmationRequest request,
        CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        if (!email.IsSuccess)
            return Result<EmailFlowResponse>.Failure(email.Error!);

        if (!CanDeliverEmail())
            return Result<EmailFlowResponse>.Failure(EmailDeliveryUnavailable());

        var user = await _users.FindByEmailAsync(email.Value.Value);
        if (user is null || user.EmailConfirmed)
            return Result<EmailFlowResponse>.Success(new EmailFlowResponse(GenericEmailFlowMessage));

        var token = await _users.GenerateEmailConfirmationTokenAsync(user);
        var delivery = await _emailSender.SendEmailConfirmationAsync(
            user.Email!,
            token,
            NormalizeReturnTo(request.ReturnTo),
            cancellationToken);
        if (!delivery.IsSuccess)
            return Result<EmailFlowResponse>.Failure(delivery.Error!);

        return Result<EmailFlowResponse>.Success(new EmailFlowResponse(GenericEmailFlowMessage));
    }

    public async Task<Result<CurrentMemberResponse>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        if (!email.IsSuccess || string.IsNullOrWhiteSpace(request.Password))
            return Result<CurrentMemberResponse>.Failure(Error.Unauthorized(
                InvalidCredentialsCode,
                "Email or password is incorrect."));

        var user = await _users.FindByEmailAsync(email.Value.Value);
        if (user is null || !user.EmailConfirmed)
            return Result<CurrentMemberResponse>.Failure(Error.Unauthorized(
                InvalidCredentialsCode,
                "Email or password is incorrect."));

        var signIn = await _signInManager.PasswordSignInAsync(
            user,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (!signIn.Succeeded)
            return Result<CurrentMemberResponse>.Failure(Error.Unauthorized(
                InvalidCredentialsCode,
                "Email or password is incorrect."));

        var member = await _members.GetByIdAsync(user.Id, cancellationToken);
        if (!member.IsSuccess)
        {
            await _signInManager.SignOutAsync();
            return Result<CurrentMemberResponse>.Failure(Error.Unavailable(
                "Auth.MemberProfileMissing",
                "The account profile could not be loaded."));
        }

        return Result<CurrentMemberResponse>.Success(ToResponse(user, member.Value));
    }

    public async Task<Result> LogoutAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _signInManager.SignOutAsync();
        return Result.Success();
    }

    public async Task<Result<CurrentMemberResponse>> GetCurrentMemberAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken)
    {
        var user = await _users.GetUserAsync(principal);
        if (user is null)
            return Result<CurrentMemberResponse>.Failure(Error.Unauthorized(
                "Auth.NotAuthenticated",
                "Sign in to continue."));

        var member = await _members.GetByIdAsync(user.Id, cancellationToken);
        if (!member.IsSuccess)
            return Result<CurrentMemberResponse>.Failure(Error.Unavailable(
                "Auth.MemberProfileMissing",
                "The account profile could not be loaded."));

        return Result<CurrentMemberResponse>.Success(ToResponse(user, member.Value));
    }

    public async Task<Result<EmailFlowResponse>> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        if (!email.IsSuccess)
            return Result<EmailFlowResponse>.Failure(email.Error!);

        if (!CanDeliverEmail())
            return Result<EmailFlowResponse>.Failure(EmailDeliveryUnavailable());

        var user = await _users.FindByEmailAsync(email.Value.Value);
        if (user is null || !user.EmailConfirmed)
            return Result<EmailFlowResponse>.Success(new EmailFlowResponse(GenericEmailFlowMessage));

        var token = await _users.GeneratePasswordResetTokenAsync(user);
        var delivery = await _emailSender.SendPasswordResetAsync(user.Email!, token, cancellationToken);
        if (!delivery.IsSuccess)
            return Result<EmailFlowResponse>.Failure(delivery.Error!);

        return Result<EmailFlowResponse>.Success(new EmailFlowResponse(GenericEmailFlowMessage));
    }

    public async Task<Result<EmailFlowResponse>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email);
        if (!email.IsSuccess)
            return Result<EmailFlowResponse>.Failure(email.Error!);

        if (string.IsNullOrWhiteSpace(request.Token))
            return Result<EmailFlowResponse>.Failure(Error.Validation(
                "Reset token is required.",
                "Auth.ResetTokenRequired"));

        if (string.IsNullOrWhiteSpace(request.NewPassword))
            return Result<EmailFlowResponse>.Failure(Error.Validation(
                "New password is required.",
                "Auth.PasswordRequired"));

        var user = await _users.FindByEmailAsync(email.Value.Value);
        if (user is null)
            return Result<EmailFlowResponse>.Failure(Error.Validation(
                "Reset token is invalid or expired.",
                "Auth.InvalidResetToken"));

        var reset = await _users.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!reset.Succeeded)
            return Result<EmailFlowResponse>.Failure(MapIdentityErrors(reset, "Auth.InvalidResetRequest"));

        return Result<EmailFlowResponse>.Success(new EmailFlowResponse("Password reset. You can now sign in."));
    }

    private bool CanDeliverEmail() => _emailSender.IsConfigured;

    private static Error EmailDeliveryUnavailable()
        => Error.Unavailable(
            "Auth.EmailDeliveryUnavailable",
            "Email delivery is not configured. Set up the email provider before registering or requesting a password reset.");

    private static Result<T> InvalidConfirmationToken<T>()
        => Result<T>.Failure(Error.Validation(
            "Confirmation token is invalid or expired.",
            "Auth.InvalidConfirmationToken"));

    private static string? NormalizeReturnTo(string? returnTo)
    {
        if (string.Equals(returnTo, "/flyer", StringComparison.Ordinal))
            return returnTo;

        const string editRoutePrefix = "/flyer/";
        return returnTo is not null
               && returnTo.StartsWith(editRoutePrefix, StringComparison.Ordinal)
               && Guid.TryParse(returnTo.AsSpan(editRoutePrefix.Length), out _)
            ? returnTo
            : null;
    }

    private static Error MapIdentityErrors(IdentityResult result, string validationCode)
    {
        if (result.Errors.Any(error => error.Code is "DuplicateEmail" or "DuplicateUserName"))
            return Error.Conflict("Auth.EmailExists", "An account with this email already exists.");

        var message = string.Join(" ", result.Errors.Select(error => error.Description));
        return Error.Validation(
            string.IsNullOrWhiteSpace(message) ? "The submitted account data is invalid." : message,
            validationCode);
    }

    private static CurrentMemberResponse ToResponse(CampusMarketIdentityUser user, Member member)
        => new(user.Id, member.Name, user.Email ?? member.Email.Value, user.EmailConfirmed);
}
