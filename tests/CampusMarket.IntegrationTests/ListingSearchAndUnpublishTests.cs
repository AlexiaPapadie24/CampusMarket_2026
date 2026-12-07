using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>
/// HTTP tests for the search/sort query string of GET /api/v1/listings
/// and for POST /api/v1/listings/{id}/unpublish (take a flyer down: Active -> Draft).
/// </summary>
public sealed class ListingSearchAndUnpublishTests
{
    // ---------- GetListings: search and sort ----------

    [Fact]
    public async Task Given_SearchAndSort_When_GettingListings_Then_ReturnsMatchingTitlesCheapestFirst()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Search Seller", "search-seller@example.edu");
        await CreateActiveListingAsync(factory.Client, sellerId, "Calculus I", askingPrice: 40m);
        await CreateActiveListingAsync(factory.Client, sellerId, "Calculus II", askingPrice: 20m);
        await CreateActiveListingAsync(factory.Client, sellerId, "Physics", askingPrice: 5m);

        using var response = await factory.Client.GetAsync("/api/v1/listings?search=calculus&sort=price");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var titles = body.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("title").GetString()!).ToList();
        Assert.Equal(new[] { "Calculus II", "Calculus I" }, titles);
        Assert.Equal(2, body.GetProperty("totalCount").GetInt32());
    }

    // ---------- UnpublishListing ----------

    [Fact]
    public async Task Given_ActiveListing_When_Unpublishing_Then_ReturnsOkAndListingLeavesTheBoard()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Unpublish Seller", "unpublish-seller@example.edu");
        var listingId = await CreateActiveListingAsync(factory.Client, sellerId, "Old notes", askingPrice: 10m);

        using var response = await factory.Client.PostAsJsonAsync($"/api/v1/listings/{listingId}/unpublish", new { sellerId });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Draft", body.GetProperty("status").GetString());

        using var board = await factory.Client.GetAsync("/api/v1/listings");
        var boardBody = await board.Content.ReadFromJsonAsync<JsonElement>();
        var ids = boardBody.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()).ToList();
        Assert.DoesNotContain(listingId, ids);
    }

    [Fact]
    public async Task Given_UnknownListing_When_Unpublishing_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonAsync(
            $"/api/v1/listings/{Guid.NewGuid()}/unpublish", new { sellerId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Given_AnotherMember_When_Unpublishing_Then_ReturnsForbidden()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Unpublish Owner", "unpublish-owner@example.edu");
        var listingId = await CreateActiveListingAsync(factory.Client, sellerId, "Old notes", askingPrice: 10m);

        using var response = await factory.Client.PostAsJsonAsync(
            $"/api/v1/listings/{listingId}/unpublish", new { sellerId = Guid.NewGuid() });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Given_DraftListing_When_Unpublishing_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Unpublish Draft", "unpublish-draft@example.edu");
        var listingId = await CreateListingAsync(factory.Client, sellerId, "Old notes", askingPrice: 10m);

        using var response = await factory.Client.PostAsJsonAsync($"/api/v1/listings/{listingId}/unpublish", new { sellerId });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Listing.NotActive", body.GetProperty("code").GetString());
    }

    // ---------- Helpers ----------

    private static async Task<Guid> CreateMemberAsync(HttpClient client, string name, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/members", new { name, email });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateListingAsync(HttpClient client, Guid sellerId, string title, decimal askingPrice)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/listings", new
        {
            sellerId,
            title,
            category = "Textbooks",
            condition = "Good",
            originalPrice = 100m,
            askingPrice,
            ageInMonths = 6
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateActiveListingAsync(HttpClient client, Guid sellerId, string title, decimal askingPrice)
    {
        var listingId = await CreateListingAsync(client, sellerId, title, askingPrice);
        using var response = await client.PostAsJsonAsync($"/api/v1/listings/{listingId}/publish", new { sellerId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return listingId;
    }
}
