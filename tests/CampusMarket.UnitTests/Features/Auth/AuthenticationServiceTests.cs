using System.Security.Claims;
using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Auth;
using CampusMarket.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace CampusMarket.UnitTests.Features.Auth;

public sealed class AuthenticationServiceTests
{
    private const string Password = "CampusMarket-Test-Password-12";

    [Theory]
    [InlineData("", "member@example.edu", "Member.NameEmpty")]
    [InlineData("Valid Name", "invalid-email", "Email.Invalid")]
    public async Task Given_InvalidMemberData_When_Registering_Then_ReturnsValidationError(
        string name,
        string email,
        string expectedCode)
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.RegisterAsync(
            new RegisterRequest(name, email, Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, expectedCode);
    }

    [Fact]
    public async Task Given_MissingPassword_When_Registering_Then_ReturnsPasswordRequired()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.RegisterAsync(
            new RegisterRequest("Member", "member@example.edu", " "),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.PasswordRequired");
    }

    [Fact]
    public async Task Given_EmailIsNotConfigured_When_Registering_Then_ReturnsUnavailable()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync(emailConfigured: false);

        var result = await context.Service.RegisterAsync(
            new RegisterRequest("Member", "member@example.edu", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryUnavailable");
    }

    [Fact]
    public async Task Given_WeakPassword_When_Registering_Then_ReturnsIdentityValidationErrors()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.RegisterAsync(
            new RegisterRequest("Member", "member@example.edu", "weak"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.RegistrationInvalid");
        Assert.Contains("at least", result.Error!.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Given_ExistingIdentityEmail_When_Registering_Then_ReturnsConflict()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateConfirmedMemberAsync("Existing Member", "member@example.edu");

        var result = await context.Service.RegisterAsync(
            new RegisterRequest("Another Member", "MEMBER@example.edu", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Conflict, "Auth.EmailExists");
    }

    [Fact]
    public async Task Given_MemberEmailAlreadyExists_When_Registering_Then_RollsBackIdentityAccount()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        var existing = Member.Create("Existing Member", "member@example.edu").Value;
        await context.Database.Members.AddAsync(existing);
        await context.Database.SaveChangesAsync();

        var result = await context.Service.RegisterAsync(
            new RegisterRequest("Another Member", "member@example.edu", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Conflict, "Member.EmailExists");
        context.Database.ChangeTracker.Clear();
        Assert.Equal(0, context.Database.Users.Count());
        Assert.Single(context.Database.Members);
    }

    [Fact]
    public async Task Given_UnitOfWorkFails_When_Registering_Then_RollsBackAccountAndProfile()
    {
        var error = Error.Unavailable("Persistence.Failed", "Database unavailable.");
        await using var context = await AuthenticationServiceTestContext.CreateAsync(
            unitOfWork: new Fakes.FailingUnitOfWork(error));

        var result = await context.Service.RegisterAsync(
            new RegisterRequest("Member", "member@example.edu", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Persistence.Failed");
        context.Database.ChangeTracker.Clear();
        Assert.Empty(context.Database.Users);
        Assert.Empty(context.Database.Members);
    }

    [Fact]
    public async Task Given_EmailDeliveryFails_When_Registering_Then_AccountRemainsCommitted()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        context.EmailSender.SendResult = Result.Failure(
            Error.Unavailable("Auth.EmailDeliveryFailed", "Email delivery failed."));

        var result = await context.Service.RegisterAsync(
            new RegisterRequest("Member", "member@example.edu", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryFailed");
        Assert.Single(context.Database.Users);
        Assert.Single(context.Database.Members);
    }

    [Fact]
    public async Task Given_ValidRegistration_When_Registering_Then_CreatesMemberAndSendsConfirmation()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.RegisterAsync(
            new RegisterRequest("Member", "member@example.edu", Password, "/flyer"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("member@example.edu", result.Value.Email);
        Assert.True(result.Value.EmailConfirmationRequired);
        Assert.Single(context.Database.Users);
        Assert.Single(context.Database.Members);
        Assert.Equal("/flyer", Assert.Single(context.EmailSender.ConfirmationEmails).ReturnTo);
    }

    [Fact]
    public async Task Given_ValidEmailAndToken_When_ConfirmingEmail_Then_SignsInAndReturnsMember()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.Service.RegisterAsync(
            new RegisterRequest("Member", "member@example.edu", Password),
            CancellationToken.None);
        var token = context.EmailSender.GetConfirmationToken("member@example.edu");

        var result = await context.Service.ConfirmEmailAsync(
            new ConfirmEmailRequest("member@example.edu", token),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Member", result.Value.Name);
        Assert.True(result.Value.EmailConfirmed);
    }

    [Fact]
    public async Task Given_InvalidEmail_When_ConfirmingEmail_Then_ReturnsValidationError()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ConfirmEmailAsync(
            new ConfirmEmailRequest("invalid-email", "token"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Email.Invalid");
    }

    [Fact]
    public async Task Given_MissingToken_When_ConfirmingEmail_Then_ReturnsTokenRequired()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ConfirmEmailAsync(
            new ConfirmEmailRequest("member@example.edu", " "),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.ConfirmationTokenRequired");
    }

    [Fact]
    public async Task Given_UnknownEmail_When_ConfirmingEmail_Then_ReturnsInvalidToken()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ConfirmEmailAsync(
            new ConfirmEmailRequest("member@example.edu", "token"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.InvalidConfirmationToken");
    }

    [Fact]
    public async Task Given_InvalidToken_When_ConfirmingEmail_Then_ReturnsInvalidToken()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateIdentityUserAsync("member@example.edu");

        var result = await context.Service.ConfirmEmailAsync(
            new ConfirmEmailRequest("member@example.edu", "invalid-token"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.InvalidConfirmationToken");
    }

    [Fact]
    public async Task Given_MissingMemberProfile_When_ConfirmingEmail_Then_ReturnsUnavailable()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        var user = await context.CreateIdentityUserAsync("member@example.edu");
        var token = await context.Users.GenerateEmailConfirmationTokenAsync(user);

        var result = await context.Service.ConfirmEmailAsync(
            new ConfirmEmailRequest("member@example.edu", token),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.MemberProfileMissing");
    }

    [Fact]
    public async Task Given_InvalidEmail_When_ResendingConfirmation_Then_ReturnsValidationError()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ResendConfirmationAsync(
            new ResendConfirmationRequest("invalid-email"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Email.Invalid");
    }

    [Fact]
    public async Task Given_EmailIsNotConfigured_When_ResendingConfirmation_Then_ReturnsUnavailable()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync(emailConfigured: false);

        var result = await context.Service.ResendConfirmationAsync(
            new ResendConfirmationRequest("member@example.edu"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryUnavailable");
    }

    [Fact]
    public async Task Given_UnknownEmail_When_ResendingConfirmation_Then_ReturnsGenericSuccessWithoutSending()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ResendConfirmationAsync(
            new ResendConfirmationRequest("unknown@example.edu"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(context.EmailSender.ConfirmationEmails);
    }

    [Fact]
    public async Task Given_ConfirmedAccount_When_ResendingConfirmation_Then_DoesNotSendAnotherEmail()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateConfirmedMemberAsync("Member", "member@example.edu");
        context.EmailSender.ConfirmationEmails.Clear();

        var result = await context.Service.ResendConfirmationAsync(
            new ResendConfirmationRequest("member@example.edu"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(context.EmailSender.ConfirmationEmails);
    }

    [Fact]
    public async Task Given_UnconfirmedAccount_When_ResendingConfirmation_Then_SendsEmailWithSafeReturnRoute()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.Service.RegisterAsync(
            new RegisterRequest("Member", "member@example.edu", Password),
            CancellationToken.None);
        context.EmailSender.ConfirmationEmails.Clear();
        var flyerId = Guid.NewGuid();

        var result = await context.Service.ResendConfirmationAsync(
            new ResendConfirmationRequest("member@example.edu", $"/flyer/{flyerId}"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal($"/flyer/{flyerId}", Assert.Single(context.EmailSender.ConfirmationEmails).ReturnTo);
    }

    [Fact]
    public async Task Given_EmailDeliveryFails_When_ResendingConfirmation_Then_ReturnsDeliveryFailure()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.Service.RegisterAsync(
            new RegisterRequest("Member", "member@example.edu", Password),
            CancellationToken.None);
        context.EmailSender.SendResult = Result.Failure(
            Error.Unavailable("Auth.EmailDeliveryFailed", "Email delivery failed."));

        var result = await context.Service.ResendConfirmationAsync(
            new ResendConfirmationRequest("member@example.edu"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryFailed");
    }

    [Theory]
    [InlineData("invalid-email", Password)]
    [InlineData("member@example.edu", " ")]
    public async Task Given_InvalidCredentials_When_SigningIn_Then_ReturnsUnauthorized(
        string email,
        string password)
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.LoginAsync(new LoginRequest(email, password), CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unauthorized, "Auth.InvalidCredentials");
    }

    [Fact]
    public async Task Given_UnknownAccount_When_SigningIn_Then_ReturnsUnauthorized()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.LoginAsync(
            new LoginRequest("unknown@example.edu", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unauthorized, "Auth.InvalidCredentials");
    }

    [Fact]
    public async Task Given_UnconfirmedAccount_When_SigningIn_Then_ReturnsUnauthorized()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateIdentityUserAsync("member@example.edu");

        var result = await context.Service.LoginAsync(
            new LoginRequest("member@example.edu", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unauthorized, "Auth.InvalidCredentials");
    }

    [Fact]
    public async Task Given_WrongPassword_When_SigningIn_Then_ReturnsUnauthorized()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateConfirmedMemberAsync("Member", "member@example.edu");

        var result = await context.Service.LoginAsync(
            new LoginRequest("member@example.edu", "Wrong-CampusMarket-Password"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unauthorized, "Auth.InvalidCredentials");
    }

    [Fact]
    public async Task Given_MissingMemberProfile_When_SigningIn_Then_ReturnsUnavailableAndSignsOut()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        var user = await context.CreateIdentityUserAsync("member@example.edu", emailConfirmed: true);

        var result = await context.Service.LoginAsync(
            new LoginRequest(user.Email!, Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.MemberProfileMissing");
    }

    [Fact]
    public async Task Given_ConfirmedMember_When_SigningIn_Then_ReturnsMemberResponse()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateConfirmedMemberAsync("Member", "member@example.edu");

        var result = await context.Service.LoginAsync(
            new LoginRequest("member@example.edu", Password),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("member@example.edu", result.Value.Email);
        Assert.True(result.Value.EmailConfirmed);
    }

    [Fact]
    public async Task Given_CancelledRequest_When_LoggingOut_Then_ThrowsCancellation()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => context.Service.LogoutAsync(cancellation.Token));
    }

    [Fact]
    public async Task Given_ActiveSession_When_LoggingOut_Then_SucceedsAndSignsOut()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateConfirmedMemberAsync("Member", "member@example.edu");

        var result = await context.Service.LogoutAsync(CancellationToken.None);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public async Task Given_NoIdentityUser_When_GettingCurrentMember_Then_ReturnsUnauthorized()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.GetCurrentMemberAsync(new ClaimsPrincipal(), CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unauthorized, "Auth.NotAuthenticated");
    }

    [Fact]
    public async Task Given_MissingMemberProfile_When_GettingCurrentMember_Then_ReturnsUnavailable()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        var user = await context.CreateIdentityUserAsync("member@example.edu");
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.ToString())],
            IdentityConstants.ApplicationScheme));

        var result = await context.Service.GetCurrentMemberAsync(principal, CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.MemberProfileMissing");
    }

    [Fact]
    public async Task Given_IdentityUserWithMemberProfile_When_GettingCurrentMember_Then_ReturnsMemberResponse()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        var member = Member.Create("Member", "member@example.edu").Value;
        await context.Database.Members.AddAsync(member);
        var user = new CampusMarketIdentityUser
        {
            Id = member.Id,
            UserName = member.Email.Value,
            Email = member.Email.Value,
            EmailConfirmed = true
        };
        var created = await context.Users.CreateAsync(user, Password);
        Assert.True(created.Succeeded);
        Assert.NotNull(await context.Database.Members.SingleOrDefaultAsync(item => item.Id == member.Id));
        user.Email = null;
        await context.Database.SaveChangesAsync();
        var principal = await context.SignInManager.CreateUserPrincipalAsync(user);

        var result = await context.Service.GetCurrentMemberAsync(principal, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(member.Email.Value, result.Value.Email);
    }

    [Fact]
    public async Task Given_InvalidEmail_When_RequestingPasswordReset_Then_ReturnsValidationError()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ForgotPasswordAsync(
            new ForgotPasswordRequest("invalid-email"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Email.Invalid");
    }

    [Fact]
    public async Task Given_EmailIsNotConfigured_When_RequestingPasswordReset_Then_ReturnsUnavailable()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync(emailConfigured: false);

        var result = await context.Service.ForgotPasswordAsync(
            new ForgotPasswordRequest("member@example.edu"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryUnavailable");
    }

    [Fact]
    public async Task Given_UnknownAccount_When_RequestingPasswordReset_Then_ReturnsGenericSuccess()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ForgotPasswordAsync(
            new ForgotPasswordRequest("unknown@example.edu"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(context.EmailSender.PasswordResetEmails);
    }

    [Fact]
    public async Task Given_UnconfirmedAccount_When_RequestingPasswordReset_Then_DoesNotSendEmail()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateIdentityUserAsync("member@example.edu");

        var result = await context.Service.ForgotPasswordAsync(
            new ForgotPasswordRequest("member@example.edu"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Empty(context.EmailSender.PasswordResetEmails);
    }

    [Fact]
    public async Task Given_ConfirmedAccount_When_RequestingPasswordReset_Then_SendsResetEmail()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateConfirmedMemberAsync("Member", "member@example.edu");

        var result = await context.Service.ForgotPasswordAsync(
            new ForgotPasswordRequest("member@example.edu"),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("member@example.edu", Assert.Single(context.EmailSender.PasswordResetEmails).Email);
    }

    [Fact]
    public async Task Given_EmailDeliveryFails_When_RequestingPasswordReset_Then_ReturnsDeliveryFailure()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateConfirmedMemberAsync("Member", "member@example.edu");
        context.EmailSender.SendResult = Result.Failure(
            Error.Unavailable("Auth.EmailDeliveryFailed", "Email delivery failed."));

        var result = await context.Service.ForgotPasswordAsync(
            new ForgotPasswordRequest("member@example.edu"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Unavailable, "Auth.EmailDeliveryFailed");
    }

    [Fact]
    public async Task Given_InvalidEmail_When_ResettingPassword_Then_ReturnsValidationError()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ResetPasswordAsync(
            new ResetPasswordRequest("invalid-email", "token", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Email.Invalid");
    }

    [Fact]
    public async Task Given_MissingToken_When_ResettingPassword_Then_ReturnsTokenRequired()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ResetPasswordAsync(
            new ResetPasswordRequest("member@example.edu", " ", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.ResetTokenRequired");
    }

    [Fact]
    public async Task Given_MissingPassword_When_ResettingPassword_Then_ReturnsPasswordRequired()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ResetPasswordAsync(
            new ResetPasswordRequest("member@example.edu", "token", " "),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.PasswordRequired");
    }

    [Fact]
    public async Task Given_UnknownAccount_When_ResettingPassword_Then_ReturnsInvalidToken()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();

        var result = await context.Service.ResetPasswordAsync(
            new ResetPasswordRequest("member@example.edu", "token", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.InvalidResetToken");
    }

    [Fact]
    public async Task Given_InvalidResetToken_When_ResettingPassword_Then_ReturnsIdentityValidationError()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateIdentityUserAsync("member@example.edu");

        var result = await context.Service.ResetPasswordAsync(
            new ResetPasswordRequest("member@example.edu", "invalid-token", Password),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.InvalidResetRequest");
    }

    [Fact]
    public async Task Given_WeakReplacementPassword_When_ResettingPassword_Then_ReturnsIdentityValidationError()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        await context.CreateIdentityUserAsync("member@example.edu");
        var token = await context.Users.GeneratePasswordResetTokenAsync(
            (await context.Users.FindByEmailAsync("member@example.edu"))!);

        var result = await context.Service.ResetPasswordAsync(
            new ResetPasswordRequest("member@example.edu", token, "weak"),
            CancellationToken.None);

        ResultAssert.Failed(result, ErrorType.Validation, "Auth.InvalidResetRequest");
    }

    [Fact]
    public async Task Given_ValidResetToken_When_ResettingPassword_Then_UpdatesCredential()
    {
        await using var context = await AuthenticationServiceTestContext.CreateAsync();
        var user = await context.CreateIdentityUserAsync("member@example.edu");
        var token = await context.Users.GeneratePasswordResetTokenAsync(user);
        const string replacementPassword = "Replacement-CampusMarket-Password-31";

        var result = await context.Service.ResetPasswordAsync(
            new ResetPasswordRequest("member@example.edu", token, replacementPassword),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.True((await context.Users.CheckPasswordAsync(user, replacementPassword)));
    }
}
