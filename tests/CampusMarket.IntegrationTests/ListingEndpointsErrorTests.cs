using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>
/// HTTP tests for the error answers of the Listings endpoints (CreateListing, UpdateListing,
/// PublishListing, DeleteListing): each test sends one request that the API must refuse
/// and checks the status code it maps the error to.
/// </summary>
public sealed class ListingEndpointsErrorTests
{
    // ---------- CreateListing ----------

    [Fact]
    public async Task Given_UnknownSeller_When_CreatingListing_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await PostListingAsync(factory.Client, Guid.NewGuid(), askingPrice: 20m);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Given_EmptyTitle_When_CreatingListing_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Create Seller", "create-seller@example.edu");

        using var response = await PostListingAsync(factory.Client, sellerId, askingPrice: 20m, title: "");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    // ---------- UpdateListing ----------

    [Fact]
    public async Task Given_DraftListing_When_Updating_Then_ReturnsOkWithNewValues()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Update Seller", "update-seller@example.edu");
        var listingId = await CreateListingAsync(factory.Client, sellerId);

        using var response = await PutListingAsync(factory.Client, listingId, "Updated title", askingPrice: 15m);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated title", body.GetProperty("title").GetString());
        Assert.Equal(15m, body.GetProperty("askingPrice").GetDecimal());
    }

    [Fact]
    public async Task Given_UnknownListing_When_Updating_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await PutListingAsync(factory.Client, Guid.NewGuid(), "Any title", askingPrice: 15m);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Given_ZeroAskingPrice_When_Updating_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Update Seller", "update-zero@example.edu");
        var listingId = await CreateListingAsync(factory.Client, sellerId);

        using var response = await PutListingAsync(factory.Client, listingId, "Free notes", askingPrice: 0m);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Given_ReservedListing_When_Updating_Then_ReturnsConflict()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var listingId = await CreateReservedListingAsync(factory, "update");

        using var response = await PutListingAsync(factory.Client, listingId, "Too late", askingPrice: 15m);

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "Listing.NotEditable");
    }

    // ---------- PublishListing ----------
    // The seller is the signed-in member (auth cookie), so these requests use a member's own client.

    [Fact]
    public async Task Given_NoSession_When_Publishing_Then_ReturnsUnauthorized()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Publish Seller", "publish-anon@example.edu");
        var listingId = await CreateListingAsync(factory.Client, seller.Id);

        using var response = await factory.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/publish", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Given_UnknownListing_When_Publishing_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Publish Seller", "publish-unknown@example.edu");

        using var response = await seller.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{Guid.NewGuid()}/publish", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Given_AnotherMember_When_Publishing_Then_ReturnsForbidden()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Publish Seller", "publish-seller@example.edu");
        var other = await factory.CreateMemberAsync("Other Member", "publish-other@example.edu");
        var listingId = await CreateListingAsync(factory.Client, seller.Id);

        using var response = await other.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/publish", null);

        await AssertErrorAsync(response, HttpStatusCode.Forbidden, "Listing.NotOwner");
    }

    [Fact]
    public async Task Given_ActiveListing_When_PublishingAgain_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Publish Seller", "publish-twice@example.edu");
        var listingId = await CreateListingAsync(factory.Client, seller.Id);
        await PublishAsync(seller.Client, listingId);

        using var response = await seller.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/publish", null);

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "Listing.NotDraft");
    }

    // ---------- DeleteListing ----------

    [Fact]
    public async Task Given_UnknownListing_When_Deleting_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.DeleteAsync($"/api/v1/listings/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Given_ReservedListing_When_Deleting_Then_ReturnsConflict()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var listingId = await CreateReservedListingAsync(factory, "delete");

        using var response = await factory.Client.DeleteAsync($"/api/v1/listings/{listingId}");

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "Listing.NotEditable");
    }

    // ---------- Helpers ----------

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode expectedStatus, string expectedCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedCode, body.GetProperty("code").GetString());
    }

    private static Task<HttpResponseMessage> PostListingAsync(HttpClient client, Guid sellerId, decimal askingPrice, string title = "Calculus book")
        => client.PostAsJsonAsync("/api/v1/listings", new
        {
            sellerId,
            title,
            category = "Textbooks",
            condition = "Good",
            originalPrice = 40m,
            askingPrice,
            ageInMonths = 6
        });

    private static Task<HttpResponseMessage> PutListingAsync(HttpClient client, Guid listingId, string title, decimal askingPrice)
        => client.PutAsJsonAsync($"/api/v1/listings/{listingId}", new
        {
            title,
            category = "Textbooks",
            condition = "Good",
            askingPrice,
            originalPrice = 40m,
            ageInMonths = 6
        });

    private static async Task<Guid> CreateMemberAsync(HttpClient client, string name, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/members", new { name, email });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    private static async Task<Guid> CreateListingAsync(HttpClient client, Guid sellerId)
    {
        using var response = await PostListingAsync(client, sellerId, askingPrice: 20m);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    private static async Task PublishAsync(HttpClient signedInSeller, Guid listingId)
    {
        using var response = await signedInSeller.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // Seller creates and publishes a listing, then a buyer reserves it.
    private static async Task<Guid> CreateReservedListingAsync(EfCoreApiFactory factory, string prefix)
    {
        var seller = await factory.CreateMemberAsync("Reserved Seller", $"{prefix}-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Reserved Buyer", $"{prefix}-buyer@example.edu");
        var listingId = await CreateListingAsync(factory.Client, seller.Id);
        await PublishAsync(seller.Client, listingId);

        using var response = await buyer.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/reservations", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return listingId;
    }
}
