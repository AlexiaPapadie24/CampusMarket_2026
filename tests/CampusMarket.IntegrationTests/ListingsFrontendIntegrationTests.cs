using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Infrastructure.Ef;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>HTTP tests for the endpoints used by the Listings and Seller screens (T4, T5).</summary>
public sealed class ListingsFrontendIntegrationTests
{
    // The seller is always the signed-in member (auth cookie): write requests use the member's own client.

    [Fact]
    public async Task Given_ReservedListing_When_SellerConfirmsSale_Then_ReturnsOkAndPersistsSoldPrice()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Sale Seller", "sale-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Sale Buyer", "sale-buyer@example.edu");
        var listingId = await CreateListingAsync(factory.Client, seller.Id, "Sale Persistence");
        await PublishAndReserveAsync(seller.Client, listingId, buyer.Client);

        using var response = await seller.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/confirm-sale",
            new { soldPrice = 15.50m });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(listingId, body.GetProperty("id").GetGuid());
        Assert.Equal("Sold", body.GetProperty("status").GetString());
        Assert.Equal(15.50m, body.GetProperty("soldPrice").GetDecimal());

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var listing = await database.Listings.SingleAsync();
        Assert.Equal(ListingStatus.Sold, listing.Status);
        Assert.Equal(15.50m, listing.SoldPrice!.Amount);
        var reservation = await database.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Completed, reservation.Status);
    }

    [Fact]
    public async Task Given_InvalidRequests_When_ConfirmingSale_Then_ReturnsMatchingErrorStatus()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Error Seller", "error-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Error Buyer", "error-buyer@example.edu");
        var listingId = await CreateListingAsync(factory.Client, seller.Id, "Sale Errors");

        // 401 – no session at all
        using (var anonymous = await factory.Client.PostAsJsonWithCsrfAsync(
                   $"/api/v1/listings/{listingId}/confirm-sale", new { soldPrice = 10m }))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        }

        // 404 – the listing does not exist
        await AssertConfirmSaleFailsAsync(seller.Client, Guid.NewGuid(), 10m,
            HttpStatusCode.NotFound, "Listing.NotFound");

        // 409 – a draft is not reserved
        await AssertConfirmSaleFailsAsync(seller.Client, listingId, 10m,
            HttpStatusCode.Conflict, "Listing.NotReserved");

        await PublishAndReserveAsync(seller.Client, listingId, buyer.Client);

        // 403 – only the seller can confirm (here the signed-in buyer tries)
        await AssertConfirmSaleFailsAsync(buyer.Client, listingId, 10m,
            HttpStatusCode.Forbidden, "Listing.NotOwner");

        // 400 – the sold price must be greater than zero
        await AssertConfirmSaleFailsAsync(seller.Client, listingId, 0m,
            HttpStatusCode.BadRequest, "Listing.SoldPriceInvalid");
    }

    [Fact]
    public async Task Given_SignedInSeller_When_GettingOwnStall_Then_ReturnsTheDraftsToo()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Draft Seller", "draft-seller@example.edu");
        var listingId = await CreateListingAsync(factory.Client, seller.Id, "Only A Draft");

        using var publicResponse = await factory.Client.GetAsync("/api/v1/listings");
        var publicBody = await publicResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, publicBody.GetProperty("totalCount").GetInt32());

        using var sellerResponse = await seller.Client.GetAsync($"/api/v1/listings?sellerId={seller.Id}");
        Assert.Equal(HttpStatusCode.OK, sellerResponse.StatusCode);
        var sellerBody = await sellerResponse.Content.ReadFromJsonAsync<JsonElement>();
        var item = Assert.Single(sellerBody.GetProperty("items").EnumerateArray().ToList());
        Assert.Equal(listingId, item.GetProperty("id").GetGuid());
        Assert.Equal("Draft", item.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Given_NoSession_When_GettingSomeonesStall_Then_ReturnsUnauthorized()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Draft Seller", "stall-anon@example.edu");

        using var response = await factory.Client.GetAsync($"/api/v1/listings?sellerId={seller.Id}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Given_AnotherMember_When_GettingSomeonesStall_Then_ReturnsForbiddenAndNoDrafts()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Draft Seller", "stall-owner@example.edu");
        var other = await factory.CreateMemberAsync("Curious Member", "stall-other@example.edu");
        await CreateListingAsync(factory.Client, seller.Id, "Secret Draft");

        using var response = await other.Client.GetAsync($"/api/v1/listings?sellerId={seller.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Listing.NotOwner", body.GetProperty("code").GetString());
    }

    [Theory]
    [InlineData("http://localhost:5173", true)]
    [InlineData("http://127.0.0.1:5173", true)]
    [InlineData("http://localhost:5500", false)]
    [InlineData("http://evil.example.com", false)]
    public async Task Given_Origin_When_SendingCorsPreflight_Then_OnlyConfiguredOriginsAreAllowed(string origin, bool allowed)
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/v1/listings");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "POST");

        using var response = await factory.Client.SendAsync(request);

        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    private static async Task AssertConfirmSaleFailsAsync(
        HttpClient signedInClient, Guid listingId, decimal soldPrice,
        HttpStatusCode expectedStatus, string expectedCode)
    {
        using var response = await signedInClient.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/confirm-sale",
            new { soldPrice });
        Assert.Equal(expectedStatus, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedCode, body.GetProperty("code").GetString());
    }

    private static async Task PublishAndReserveAsync(HttpClient signedInSeller, Guid listingId, HttpClient buyerClient)
    {
        using var publishResponse = await signedInSeller.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);

        using var reserveResponse = await buyerClient.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/reservations", null);
        Assert.Equal(HttpStatusCode.Created, reserveResponse.StatusCode);
    }

    private static async Task<Guid> CreateListingAsync(HttpClient client, Guid sellerId, string title)
    {
        using var response = await client.PostAsJsonAsync(
            "/api/v1/listings",
            new
            {
                sellerId,
                title,
                category = "Textbooks",
                condition = "Good",
                originalPrice = 40m,
                askingPrice = 20m,
                ageInMonths = 6
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }
}
