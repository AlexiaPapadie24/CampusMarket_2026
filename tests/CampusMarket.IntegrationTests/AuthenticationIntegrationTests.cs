using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CampusMarket.Api.Infrastructure.Ef;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CampusMarket.IntegrationTests;

public sealed class AuthenticationIntegrationTests
{
    private const string Password = "CampusMarket-Test-Password-12";

    [Fact]
    public async Task Given_ValidRegistration_When_ConfirmingAndSigningIn_Then_PersistsMemberAndCreatesCookieSession()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        using var client = factory.CreateClient(new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactoryClientOptions
        {
            HandleCookies = true
        });

        using var registerResponse = await client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/register",
            new { name = "New Member", email = "new-member@example.edu", password = Password });

        Assert.Equal(HttpStatusCode.Created, registerResponse.StatusCode);
        var registration = await registerResponse.Content.ReadFromJsonAsync<JsonElement>();
        var memberId = registration.GetProperty("id").GetGuid();
        Assert.Equal("new-member@example.edu", registration.GetProperty("email").GetString());
        Assert.True(registration.GetProperty("emailConfirmationRequired").GetBoolean());
        Assert.False(registration.TryGetProperty("developmentConfirmationToken", out _));
        var confirmationToken = factory.EmailSender.GetConfirmationToken("new-member@example.edu");

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var member = await database.Members.SingleAsync();
            var user = await database.Users.SingleAsync();
            Assert.Equal(memberId, member.Id);
            Assert.Equal(memberId, user.Id);
            Assert.Equal("New Member", member.Name);
            Assert.Equal("new-member@example.edu", member.Email.Value);
            Assert.False(user.EmailConfirmed);
            Assert.NotEqual(Password, user.PasswordHash);
        }

        using var confirmationResponse = await client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/confirm-email",
            new { email = "new-member@example.edu", token = confirmationToken });
        Assert.Equal(HttpStatusCode.OK, confirmationResponse.StatusCode);
        var confirmation = await confirmationResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(memberId, confirmation.GetProperty("id").GetGuid());
        Assert.True(confirmation.GetProperty("emailConfirmed").GetBoolean());
        Assert.Contains(confirmationResponse.Headers.GetValues("Set-Cookie"), value =>
            value.Contains("CampusMarket.Auth", StringComparison.Ordinal)
            && value.Contains("httponly", StringComparison.OrdinalIgnoreCase));

        using var currentResponse = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.OK, currentResponse.StatusCode);
        var current = await currentResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(memberId, current.GetProperty("id").GetGuid());
        Assert.Equal("New Member", current.GetProperty("name").GetString());
        Assert.True(current.GetProperty("emailConfirmed").GetBoolean());

        using var logoutResponse = await client.PostAsJsonWithCsrfAsync("/api/v1/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);
        using var signedOutResponse = await client.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, signedOutResponse.StatusCode);
    }

    [Fact]
    public async Task Given_InvalidEmail_When_Registering_Then_RejectsInputWithoutCreatingAccount()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/register",
            new { name = "Valid Name", email = "not-an-email", password = Password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Email.Invalid", body.GetProperty("code").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await database.Members.CountAsync());
        Assert.Equal(0, await database.Users.CountAsync());
    }

    [Fact]
    public async Task Given_EightCharacterPassword_When_Registering_Then_CreatesAccount()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/register",
            new { name = "Eight Character", email = "eight-character@example.edu", password = "A1b2C3d4" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await database.Members.CountAsync());
        Assert.Equal(1, await database.Users.CountAsync());
    }

    [Fact]
    public async Task Given_SevenCharacterPassword_When_Registering_Then_RejectsInputWithoutCreatingAccount()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/register",
            new { name = "Seven Character", email = "seven-character@example.edu", password = "A1b2C3d" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await database.Members.CountAsync());
        Assert.Equal(0, await database.Users.CountAsync());
    }

    [Fact]
    public async Task Given_EmailSenderIsNotConfigured_When_Registering_Then_ReturnsUnavailableWithoutCreatingAccount()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync(emailConfigured: false);

        using var response = await factory.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/register",
            new { name = "No Email", email = "no-email@example.edu", password = Password });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Auth.EmailDeliveryUnavailable", body.GetProperty("code").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await database.Members.CountAsync());
        Assert.Equal(0, await database.Users.CountAsync());
    }

    [Fact]
    public async Task Given_UnconfirmedAccount_When_SigningIn_Then_RejectsCredentials()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        await factory.CreateMemberAsync("Confirmed Member", "confirmed@example.edu");

        using var registration = await factory.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/register",
            new { name = "Pending Member", email = "pending@example.edu", password = Password });
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        Assert.False(
            (await registration.Content.ReadFromJsonAsync<JsonElement>())
            .TryGetProperty("developmentConfirmationToken", out _));

        using var unconfirmedLogin = await factory.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/login",
            new { email = "pending@example.edu", password = Password });
        using var incorrectPasswordLogin = await factory.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/login",
            new { email = "confirmed@example.edu", password = "Incorrect-CampusMarket-Password" });
        using var unknownAccountLogin = await factory.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/login",
            new { email = "unknown@example.edu", password = Password });

        Assert.Equal(HttpStatusCode.Unauthorized, unconfirmedLogin.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, incorrectPasswordLogin.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownAccountLogin.StatusCode);
        Assert.False(unconfirmedLogin.Headers.Contains("Set-Cookie"));

        var unconfirmedBody = await unconfirmedLogin.Content.ReadFromJsonAsync<JsonElement>();
        var incorrectPasswordBody = await incorrectPasswordLogin.Content.ReadFromJsonAsync<JsonElement>();
        var unknownAccountBody = await unknownAccountLogin.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Auth.InvalidCredentials", unconfirmedBody.GetProperty("code").GetString());
        Assert.Equal(
            unconfirmedBody.GetProperty("message").GetString(),
            incorrectPasswordBody.GetProperty("message").GetString());
        Assert.Equal(
            unconfirmedBody.GetProperty("message").GetString(),
            unknownAccountBody.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Given_ExistingEmail_When_RegisteringAgain_Then_ReturnsConflict()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        await factory.CreateMemberAsync("Existing Account", "duplicate@example.edu");

        using var response = await factory.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/register",
            new { name = "Duplicate Account", email = "DUPLICATE@example.edu", password = Password });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Auth.EmailExists", body.GetProperty("code").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await database.Users.CountAsync());
        Assert.Equal(1, await database.Members.CountAsync());
    }

    [Fact]
    public async Task Given_ValidResetToken_When_ResettingPassword_Then_OldPasswordStopsWorking()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var member = await factory.CreateMemberAsync("Reset Member", "reset@example.edu");

        using var logout = await member.Client.PostAsJsonWithCsrfAsync("/api/v1/auth/logout", null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        using var forgot = await member.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/forgot-password",
            new { email = member.Email });
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
        var forgotBody = await forgot.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(forgotBody.TryGetProperty("developmentToken", out _));
        var token = factory.EmailSender.GetPasswordResetToken(member.Email);

        const string replacementPassword = "Replacement-CampusMarket-Password-31";
        using var reset = await member.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/reset-password",
            new { email = member.Email, token, newPassword = replacementPassword });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        using var oldLogin = await member.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/login",
            new { email = member.Email, password = Password });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        using var newLogin = await member.Client.PostAsJsonWithCsrfAsync(
            "/api/v1/auth/login",
            new { email = member.Email, password = replacementPassword });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Fact]
    public async Task Given_MissingAntiforgeryToken_When_Registering_Then_RejectsRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new { name = "No CSRF", email = "csrf@example.edu", password = Password });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Security.InvalidAntiforgeryToken", body.GetProperty("code").GetString());
    }
}
