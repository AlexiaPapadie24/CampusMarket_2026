using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CampusMarket.Api.Infrastructure.Ef;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CampusMarket.IntegrationTests;

public sealed class MemberIntegrationTests
{
    [Fact]
    public async Task Given_ValidMemberData_When_CreatingMember_Then_ReturnsCreatedAndPersistsMember()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonAsync(
            "/api/v1/members",
            new { name = "Integration Member", email = "integration@example.edu" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var memberId = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, memberId);
        Assert.Equal("Integration Member", body.GetProperty("name").GetString());
        Assert.Equal("integration@example.edu", body.GetProperty("email").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var member = await database.Members.SingleAsync();
        Assert.Equal(memberId, member.Id);
        Assert.Equal("Integration Member", member.Name);
        Assert.Equal("integration@example.edu", member.Email.Value);
    }

    [Theory]
    [InlineData("", "valid@example.edu")]
    [InlineData("Valid Name", "not-an-email")]
    public async Task Given_InvalidMemberData_When_CreatingMember_Then_ReturnsBadRequestWithoutPersistingMember(
        string name,
        string email)
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonAsync(
            "/api/v1/members",
            new { name, email });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Validation.Invalid", body.GetProperty("code").GetString());

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(0, await database.Members.CountAsync());
    }

    [Fact]
    public async Task Given_ExistingMember_When_GettingMemberById_Then_ReturnsOkWithMemberPayload()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var memberId = await CreateMemberAsync(factory.Client, "Existing Member", "existing@example.edu");

        using var response = await factory.Client.GetAsync($"/api/v1/members/{memberId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(memberId, body.GetProperty("id").GetGuid());
        Assert.Equal("Existing Member", body.GetProperty("name").GetString());
        Assert.Equal("existing@example.edu", body.GetProperty("email").GetString());
    }

    [Fact]
    public async Task Given_NonexistentMemberId_When_GettingMemberById_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var missingMemberId = Guid.NewGuid();

        using var response = await factory.Client.GetAsync($"/api/v1/members/{missingMemberId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Member.NotFound", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_MembersInDatabase_When_GettingMembers_Then_ReturnsOkWithFullMemberArray()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var firstMemberId = await CreateMemberAsync(factory.Client, "First Member", "first@example.edu");
        var secondMemberId = await CreateMemberAsync(factory.Client, "Second Member", "second@example.edu");

        using var response = await factory.Client.GetAsync("/api/v1/members");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var members = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, members.ValueKind);
        Assert.Equal(2, members.GetArrayLength());

        var returnedMembers = members.EnumerateArray().ToDictionary(
            member => member.GetProperty("id").GetGuid());
        Assert.Equal(2, returnedMembers.Count);
        Assert.Equal("First Member", returnedMembers[firstMemberId].GetProperty("name").GetString());
        Assert.Equal("first@example.edu", returnedMembers[firstMemberId].GetProperty("email").GetString());
        Assert.Equal("Second Member", returnedMembers[secondMemberId].GetProperty("name").GetString());
        Assert.Equal("second@example.edu", returnedMembers[secondMemberId].GetProperty("email").GetString());
    }

    [Fact]
    public async Task Given_EmptyDatabase_When_GettingMembers_Then_ReturnsOkWithEmptyArray()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.GetAsync("/api/v1/members");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, body.ValueKind);
        Assert.Equal(0, body.GetArrayLength());
        Assert.Equal("[]", body.GetRawText());
    }

    private static async Task<Guid> CreateMemberAsync(HttpClient client, string name, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/members", new { name, email });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var memberId = body.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, memberId);
        Assert.Equal(name, body.GetProperty("name").GetString());
        Assert.Equal(email, body.GetProperty("email").GetString());

        return memberId;
    }
}
