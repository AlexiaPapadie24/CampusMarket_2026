using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>
/// HTTP tests for the reservation routes: all of them need a signed-in member,
/// and the member is read from the auth cookie, never from the request body.
/// </summary>
public sealed class ReservationEndpointsTests
{
    // ---------- GET /me/reservations ----------

    [Fact]
    public async Task Given_NoSession_When_GettingMyReservations_Then_ReturnsUnauthorized()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.GetAsync("/api/v1/me/reservations");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Given_MemberWithoutReservations_When_GettingMyReservations_Then_ReturnsEmptyList()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var member = await factory.CreateMemberAsync("Empty Buyer", "empty-buyer@example.edu");

        using var response = await member.Client.GetAsync("/api/v1/me/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, body.GetArrayLength());
    }

    [Fact]
    public async Task Given_ReservationOfAnotherMember_When_GettingMyReservations_Then_ReturnsOnlyMine()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller", "mine-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Buyer", "mine-buyer@example.edu");
        var stranger = await factory.CreateMemberAsync("Stranger", "mine-stranger@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client, seller.Id);
        var reservationId = await ReserveAsync(buyer.Client, listingId);

        using var mine = await buyer.Client.GetAsync("/api/v1/me/reservations");
        using var theirs = await stranger.Client.GetAsync("/api/v1/me/reservations");

        var mineBody = await mine.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, mineBody.GetArrayLength());
        Assert.Equal(reservationId, mineBody[0].GetProperty("id").GetGuid());
        Assert.Equal("Active", mineBody[0].GetProperty("status").GetString());
        var theirsBody = await theirs.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, theirsBody.GetArrayLength());
    }

    // ---------- POST /listings/{id}/reservations ----------

    [Fact]
    public async Task Given_NoSession_When_Reserving_Then_ReturnsUnauthorized()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller", "anon-seller@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client, seller.Id);

        using var response = await factory.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/reservations", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Given_SignedInBuyer_When_Reserving_Then_UsesTheMemberFromTheCookie()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller", "cookie-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Buyer", "cookie-buyer@example.edu");
        var other = await factory.CreateMemberAsync("Other", "cookie-other@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client, seller.Id);

        // A forged buyerId in the body must be ignored.
        using var response = await buyer.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/reservations", new { buyerId = other.Id });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(buyer.Id, body.GetProperty("buyerId").GetGuid());
    }

    [Fact]
    public async Task Given_SellerOfTheListing_When_Reserving_Then_IsRejected()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller", "own-seller@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client, seller.Id);

        using var response = await seller.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/reservations", null);

        Assert.False(response.IsSuccessStatusCode);
    }

    // ---------- POST /reservations/{id}/cancel ----------

    [Fact]
    public async Task Given_NoSession_When_Cancelling_Then_ReturnsUnauthorized()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/reservations/{Guid.NewGuid()}/cancel", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Given_ActiveReservation_When_BuyerCancels_Then_ReturnsOkAndCancelled()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller", "cancel-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Buyer", "cancel-buyer@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client, seller.Id);
        var reservationId = await ReserveAsync(buyer.Client, listingId);

        using var response = await buyer.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/reservations/{reservationId}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Cancelled", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Given_UnknownReservation_When_Cancelling_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var buyer = await factory.CreateMemberAsync("Buyer", "unknown-buyer@example.edu");

        using var response = await buyer.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/reservations/{Guid.NewGuid()}/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Given_ReservationOfAnotherBuyer_When_Cancelling_Then_ReturnsForbidden()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller", "other-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Buyer", "other-buyer@example.edu");
        var intruder = await factory.CreateMemberAsync("Intruder", "other-intruder@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client, seller.Id);
        var reservationId = await ReserveAsync(buyer.Client, listingId);

        using var response = await intruder.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/reservations/{reservationId}/cancel", null);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Given_AlreadyCancelled_When_CancellingAgain_Then_ReturnsConflict()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller", "twice-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Buyer", "twice-buyer@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client, seller.Id);
        var reservationId = await ReserveAsync(buyer.Client, listingId);
        (await buyer.Client.PostAsJsonWithCsrfAsync($"/api/v1/reservations/{reservationId}/cancel", null)).Dispose();

        using var response = await buyer.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/reservations/{reservationId}/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---------- helpers ----------

    // The listing is created with the seller id in the body, then published by the signed-in seller.
    private static async Task<Guid> CreatePublishedListingAsync(HttpClient signedInSeller, Guid sellerId)
    {
        using var created = await signedInSeller.PostAsJsonAsync("/api/v1/listings", new
        {
            sellerId,
            title = "Calculus book",
            category = "Textbooks",
            condition = "Good",
            originalPrice = 200m,
            askingPrice = 100m,
            ageInMonths = 12
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var listingId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using var published = await signedInSeller.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/publish", null);
        Assert.Equal(HttpStatusCode.OK, published.StatusCode);
        return listingId;
    }

    private static async Task<Guid> ReserveAsync(HttpClient signedInBuyer, Guid listingId)
    {
        using var response = await signedInBuyer.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/reservations", null);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
}
