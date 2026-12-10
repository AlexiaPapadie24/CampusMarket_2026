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
    [Fact]
    public async Task Given_ReservedListing_When_SellerConfirmsSale_Then_ReturnsOkAndPersistsSoldPrice()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Sale Seller", "sale-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Sale Buyer", "sale-buyer@example.edu");
        var listingId = await CreateListingAsync(factory.Client, sellerId, "Sale Persistence");
        await PublishAndReserveAsync(factory.Client, listingId, sellerId, buyer.Client);

        using var response = await factory.Client.PostAsJsonAsync(
            $"/api/v1/listings/{listingId}/confirm-sale",
            new { sellerId, soldPrice = 15.50m });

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
        var sellerId = await CreateMemberAsync(factory.Client, "Error Seller", "error-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Error Buyer", "error-buyer@example.edu");
        var listingId = await CreateListingAsync(factory.Client, sellerId, "Sale Errors");

        // 404 – the listing does not exist
        await AssertConfirmSaleFailsAsync(factory.Client, Guid.NewGuid(), sellerId, 10m,
            HttpStatusCode.NotFound, "Listing.NotFound");

        // 409 – a draft is not reserved
        await AssertConfirmSaleFailsAsync(factory.Client, listingId, sellerId, 10m,
            HttpStatusCode.Conflict, "Listing.NotReserved");

        await PublishAndReserveAsync(factory.Client, listingId, sellerId, buyer.Client);

        // 403 – only the seller can confirm
        await AssertConfirmSaleFailsAsync(factory.Client, listingId, buyer.Id, 10m,
            HttpStatusCode.Forbidden, "Listing.NotOwner");

        // 400 – the sold price must be greater than zero
        await AssertConfirmSaleFailsAsync(factory.Client, listingId, sellerId, 0m,
            HttpStatusCode.BadRequest, "Listing.SoldPriceInvalid");
    }

    [Fact]
    public async Task Given_SellerId_When_GettingListings_Then_ReturnsTheSellersDraftsToo()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Draft Seller", "draft-seller@example.edu");
        var listingId = await CreateListingAsync(factory.Client, sellerId, "Only A Draft");

        using var publicResponse = await factory.Client.GetAsync("/api/v1/listings");
        var publicBody = await publicResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, publicBody.GetProperty("totalCount").GetInt32());

        using var sellerResponse = await factory.Client.GetAsync($"/api/v1/listings?sellerId={sellerId}");
        Assert.Equal(HttpStatusCode.OK, sellerResponse.StatusCode);
        var sellerBody = await sellerResponse.Content.ReadFromJsonAsync<JsonElement>();
        var item = Assert.Single(sellerBody.GetProperty("items").EnumerateArray().ToList());
        Assert.Equal(listingId, item.GetProperty("id").GetGuid());
        Assert.Equal("Draft", item.GetProperty("status").GetString());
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
        HttpClient client, Guid listingId, Guid sellerId, decimal soldPrice,
        HttpStatusCode expectedStatus, string expectedCode)
    {
        using var response = await client.PostAsJsonAsync(
            $"/api/v1/listings/{listingId}/confirm-sale",
            new { sellerId, soldPrice });
        Assert.Equal(expectedStatus, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedCode, body.GetProperty("code").GetString());
    }

    private static async Task PublishAndReserveAsync(HttpClient client, Guid listingId, Guid sellerId, HttpClient buyerClient)
    {
        using var publishResponse = await client.PostAsJsonAsync($"/api/v1/listings/{listingId}/publish", new { sellerId });
        Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);

        using var reserveResponse = await buyerClient.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/reservations", null);
        Assert.Equal(HttpStatusCode.Created, reserveResponse.StatusCode);
    }

    private static async Task<Guid> CreateMemberAsync(HttpClient client, string name, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/members", new { name, email });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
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
