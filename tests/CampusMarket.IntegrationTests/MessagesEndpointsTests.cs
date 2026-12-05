using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>HTTP integration tests for buyer-seller chat on /api/v1/listings/{id}/messages.</summary>
public sealed class MessagesEndpointsTests
{
    [Fact]
    public async Task Given_BuyerAndSeller_When_ExchangingMessages_Then_PersistsAndReturnsConversation()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var client = factory.Client;

        var sellerId = await CreateMemberAsync(client, "Seller Maria", "seller-chat@example.edu");
        var buyerId = await CreateMemberAsync(client, "Buyer Andrei", "buyer-chat@example.edu");
        var listingId = await CreateListingAsync(client, sellerId);

        using var send1 = await client.PostAsJsonAsync($"/api/v1/listings/{listingId}/messages", new
        {
            senderId = buyerId,
            body = "Buna! Ne putem vedea in Copou?"
        });
        Assert.Equal(HttpStatusCode.Created, send1.StatusCode);

        using var send2 = await client.PostAsJsonAsync($"/api/v1/listings/{listingId}/messages", new
        {
            senderId = sellerId,
            recipientId = buyerId,
            body = "Sigur, maine la 14:00 la corp A."
        });
        Assert.Equal(HttpStatusCode.Created, send2.StatusCode);

        using var getRes = await client.GetAsync($"/api/v1/listings/{listingId}/messages?memberId={buyerId}");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        var messages = await getRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, messages.GetArrayLength());
        Assert.Equal("Buna! Ne putem vedea in Copou?", messages[0].GetProperty("body").GetString());
        Assert.Equal("Sigur, maine la 14:00 la corp A.", messages[1].GetProperty("body").GetString());
    }

    [Fact]
    public async Task Given_EmptyMessage_When_Posting_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var client = factory.Client;

        var sellerId = await CreateMemberAsync(client, "Seller Two", "seller2-chat@example.edu");
        var buyerId = await CreateMemberAsync(client, "Buyer Two", "buyer2-chat@example.edu");
        var listingId = await CreateListingAsync(client, sellerId);

        using var response = await client.PostAsJsonAsync($"/api/v1/listings/{listingId}/messages", new
        {
            senderId = buyerId,
            body = "   "
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    private static async Task<Guid> CreateMemberAsync(HttpClient client, string name, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/members", new { name, email });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateListingAsync(HttpClient client, Guid sellerId)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/listings", new
        {
            sellerId,
            title = "Manual Fizica",
            category = "Textbooks",
            condition = "Good",
            originalPrice = 100m,
            askingPrice = 50m,
            ageInMonths = 6
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
}
