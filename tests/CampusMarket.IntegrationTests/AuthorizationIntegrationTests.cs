using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>
/// Regression tests for the security review: every listing/reservation write requires an
/// authenticated cookie, the identity always comes from that cookie, and ownership is checked.
/// </summary>
public sealed class AuthorizationIntegrationTests
{
    [Theory]
    [InlineData("POST", "/api/v1/listings")]
    [InlineData("PUT", "/api/v1/listings/22222222-2222-2222-2222-222222222222")]
    [InlineData("DELETE", "/api/v1/listings/22222222-2222-2222-2222-222222222222")]
    [InlineData("POST", "/api/v1/listings/22222222-2222-2222-2222-222222222222/publish")]
    [InlineData("POST", "/api/v1/listings/22222222-2222-2222-2222-222222222222/unpublish")]
    [InlineData("POST", "/api/v1/listings/22222222-2222-2222-2222-222222222222/confirm-sale")]
    [InlineData("POST", "/api/v1/listings/22222222-2222-2222-2222-222222222222/reservations")]
    [InlineData("POST", "/api/v1/reservations/22222222-2222-2222-2222-222222222222/cancel")]
    [InlineData("GET", "/api/v1/me/reservations")]
    [InlineData("GET", "/api/v1/listings?sellerId=22222222-2222-2222-2222-222222222222")]
    public async Task Given_UnauthenticatedClient_When_CallingProtectedRoute_Then_ReturnsUnauthorized(
        string method,
        string path)
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        using var response = await factory.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Given_NonOwner_When_UpdatingOrDeletingListing_Then_ReturnsForbidden()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Owner Seller", "owner-listing@example.edu");
        var other = await factory.CreateMemberAsync("Other Seller", "other-listing@example.edu");
        var listingId = await CreateListingAsync(seller.Client);

        using var updateResponse = await other.Client.PutAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}", new
        {
            title = "Hijacked",
            category = "Textbooks",
            condition = "Good",
            askingPrice = 1m,
            originalPrice = 10m,
            ageInMonths = 1
        });
        Assert.Equal(HttpStatusCode.Forbidden, updateResponse.StatusCode);
        var updateBody = await updateResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Listing.NotOwner", updateBody.GetProperty("code").GetString());

        using var deleteResponse = await other.Client.DeleteWithCsrfAsync($"/api/v1/listings/{listingId}");
        Assert.Equal(HttpStatusCode.Forbidden, deleteResponse.StatusCode);
        var deleteBody = await deleteResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Listing.NotOwner", deleteBody.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_AuthenticatedNonOwner_When_FilteringListingsBySeller_Then_ReturnsForbidden()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Filter Seller", "filter-seller@example.edu");
        var other = await factory.CreateMemberAsync("Filter Other", "filter-other@example.edu");
        await CreateListingAsync(seller.Client);

        using var response = await other.Client.GetAsync($"/api/v1/listings?sellerId={seller.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Listing.NotOwner", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_ForgedSellerIdInBody_When_CreatingListing_Then_UsesTheCookieIdentity()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Cookie Seller", "cookie-seller@example.edu");
        var other = await factory.CreateMemberAsync("Forged Seller", "forged-seller@example.edu");

        using var response = await seller.Client.PostAsJsonWithCsrfAsync("/api/v1/listings", new
        {
            sellerId = other.Id,
            title = "Cookie identity",
            category = "Textbooks",
            condition = "Good",
            askingPrice = 10m,
            originalPrice = 20m,
            ageInMonths = 3
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(seller.Id, body.GetProperty("sellerId").GetGuid());
        Assert.NotEqual(other.Id, body.GetProperty("sellerId").GetGuid());
    }

    [Fact]
    public async Task Given_AuthenticatedWriterWithoutCsrfToken_When_CreatingListing_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Csrf Seller", "csrf-seller@example.edu");

        using var response = await seller.Client.PostAsJsonAsync("/api/v1/listings", new
        {
            title = "No token",
            category = "Textbooks",
            condition = "Good",
            askingPrice = 10m,
            originalPrice = 20m,
            ageInMonths = 3
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Security.InvalidAntiforgeryToken", body.GetProperty("code").GetString());
    }

    private static async Task<Guid> CreateListingAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonWithCsrfAsync("/api/v1/listings", new
        {
            title = "Authorization listing",
            category = "Textbooks",
            condition = "Good",
            askingPrice = 10m,
            originalPrice = 20m,
            ageInMonths = 3
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }
}
