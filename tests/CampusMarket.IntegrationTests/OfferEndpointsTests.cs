using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>
/// HTTP tests for price offers: make an offer, counter, accept (which reserves the listing),
/// and the error answers. Every request uses a signed-in member and a CSRF token.
/// </summary>
public sealed class OfferEndpointsTests
{
    [Fact]
    public async Task Given_OfferAndCounter_When_BuyerAccepts_Then_ListingIsReservedAtTheAgreedPrice()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Offer Seller", "offer-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Offer Buyer", "offer-buyer@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client);   // asking price 100

        var offerId = await MakeOfferAsync(buyer.Client, listingId, 70m);

        using (var counter = await seller.Client.PostAsJsonWithCsrfAsync($"/api/v1/offers/{offerId}/counter", new { amount = 85m }))
        {
            Assert.Equal(HttpStatusCode.OK, counter.StatusCode);
            var body = await counter.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Countered", body.GetProperty("status").GetString());
            Assert.Equal(buyer.Id, body.GetProperty("waitingFor").GetGuid());
        }

        using (var accept = await buyer.Client.PostAsJsonWithCsrfAsync($"/api/v1/offers/{offerId}/accept", null))
        {
            Assert.Equal(HttpStatusCode.OK, accept.StatusCode);
            var body = await accept.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Accepted", body.GetProperty("status").GetString());
            Assert.Equal(85m, body.GetProperty("agreedPrice").GetDecimal());
        }

        using var listing = await factory.Client.GetAsync($"/api/v1/listings/{listingId}");
        var listingBody = await listing.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Reserved", listingBody.GetProperty("status").GetString());

        using var reservations = await buyer.Client.GetAsync("/api/v1/me/reservations");
        var reservationsBody = await reservations.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, reservationsBody.GetArrayLength());
    }

    [Fact]
    public async Task Given_OpenOffer_When_BothSidesListTheirOffers_Then_EachSeesIt()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("List Seller", "offer-list-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("List Buyer", "offer-list-buyer@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client);
        var offerId = await MakeOfferAsync(buyer.Client, listingId, 60m);

        foreach (var client in new[] { seller.Client, buyer.Client })
        {
            using var response = await client.GetAsync("/api/v1/me/offers");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(offerId, Assert.Single(body.EnumerateArray().ToList()).GetProperty("id").GetGuid());
        }
    }

    [Fact]
    public async Task Given_AnOpenOffer_When_TheSameBuyerOffersAgain_Then_ReturnsConflict()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Twice Seller", "offer-twice-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Twice Buyer", "offer-twice-buyer@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client);
        await MakeOfferAsync(buyer.Client, listingId, 60m);

        using var response = await buyer.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/offers", new { amount = 65m });

        await AssertErrorAsync(response, HttpStatusCode.Conflict, "Offer.AlreadyOpen");
    }

    [Fact]
    public async Task Given_OfferNotBelowAskingPrice_When_MakingIt_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Price Seller", "offer-price-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Price Buyer", "offer-price-buyer@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client);

        using var response = await buyer.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/offers", new { amount = 100m });

        await AssertErrorAsync(response, HttpStatusCode.BadRequest, "Offer.NotBelowAskingPrice");
    }

    [Fact]
    public async Task Given_AnotherMember_When_AnsweringAnOffer_Then_ReturnsForbidden()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Owner Seller", "offer-owner-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Owner Buyer", "offer-owner-buyer@example.edu");
        var stranger = await factory.CreateMemberAsync("Stranger", "offer-stranger@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client);
        var offerId = await MakeOfferAsync(buyer.Client, listingId, 60m);

        using var response = await stranger.Client.PostAsJsonWithCsrfAsync($"/api/v1/offers/{offerId}/accept", null);

        await AssertErrorAsync(response, HttpStatusCode.Forbidden, "Offer.NotParticipant");
    }

    [Theory]
    [InlineData("POST", "/api/v1/listings/22222222-2222-2222-2222-222222222222/offers")]
    [InlineData("POST", "/api/v1/offers/22222222-2222-2222-2222-222222222222/accept")]
    [InlineData("POST", "/api/v1/offers/22222222-2222-2222-2222-222222222222/reject")]
    [InlineData("POST", "/api/v1/offers/22222222-2222-2222-2222-222222222222/counter")]
    [InlineData("GET", "/api/v1/me/offers")]
    public async Task Given_NoSession_When_CallingAnOfferRoute_Then_ReturnsUnauthorized(string method, string path)
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);

        using var response = await factory.Client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ---------- Helpers ----------

    private static async Task<Guid> CreatePublishedListingAsync(HttpClient sellerClient)
    {
        using var created = await sellerClient.PostAsJsonWithCsrfAsync("/api/v1/listings", new
        {
            title = "Offer book",
            category = "Textbooks",
            condition = "Good",
            originalPrice = 200m,
            askingPrice = 100m,
            ageInMonths = 12
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var listingId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using var published = await sellerClient.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, published.StatusCode);
        return listingId;
    }

    private static async Task<Guid> MakeOfferAsync(HttpClient buyerClient, Guid listingId, decimal amount)
    {
        using var response = await buyerClient.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/offers", new { amount });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private static async Task AssertErrorAsync(HttpResponseMessage response, HttpStatusCode expectedStatus, string expectedCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedCode, body.GetProperty("code").GetString());
    }
}
