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
    public async Task Given_ExistingMember_When_GettingMemberById_Then_ReturnsOkWithMemberPayload()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var member = await factory.CreateMemberAsync("Existing Member", "existing@example.edu");

        using var response = await factory.Client.GetAsync($"/api/v1/members/{member.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(member.Id, body.GetProperty("id").GetGuid());
        Assert.Equal("Existing Member", body.GetProperty("name").GetString());
        Assert.False(body.TryGetProperty("email", out _));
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
        var firstMember = await factory.CreateMemberAsync("First Member", "first@example.edu");
        var secondMember = await factory.CreateMemberAsync("Second Member", "second@example.edu");

        using var response = await factory.Client.GetAsync("/api/v1/members");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var members = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, members.ValueKind);
        Assert.Equal(2, members.GetArrayLength());

        var returnedMembers = members.EnumerateArray().ToDictionary(
            member => member.GetProperty("id").GetGuid());
        Assert.Equal(2, returnedMembers.Count);
        Assert.Equal("First Member", returnedMembers[firstMember.Id].GetProperty("name").GetString());
        Assert.False(returnedMembers[firstMember.Id].TryGetProperty("email", out _));
        Assert.Equal("Second Member", returnedMembers[secondMember.Id].GetProperty("name").GetString());
        Assert.False(returnedMembers[secondMember.Id].TryGetProperty("email", out _));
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

}
