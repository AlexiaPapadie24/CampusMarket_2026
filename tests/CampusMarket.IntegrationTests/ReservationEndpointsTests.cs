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
    [Fact]
    public async Task Given_MemberWithoutReservations_When_GettingReservations_Then_ReturnsEmptyList()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var buyer = await factory.CreateMemberAsync("Empty Buyer", "empty-buyer@example.edu");

        using var response = await buyer.Client.GetAsync("/api/v1/me/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, body.GetArrayLength());
    }

    [Fact]
    public async Task Given_ReservedListing_When_GettingReservations_Then_ReturnsTheReservation()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var (buyer, reservationId) = await CreateReservationAsync(factory, "get");

        using var response = await buyer.Client.GetAsync("/api/v1/me/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, body.GetArrayLength());
        Assert.Equal(reservationId, body[0].GetProperty("id").GetGuid());
        Assert.Equal("Active", body[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Given_AnotherMember_When_GettingReservations_Then_DoesNotSeeSomeoneElsesReservation()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var (_, reservationId) = await CreateReservationAsync(factory, "private");
        var other = await factory.CreateMemberAsync("Private Buyer", "private-other@example.edu");

        using var response = await other.Client.GetAsync("/api/v1/me/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, body.GetArrayLength());
        Assert.DoesNotContain(body.EnumerateArray(), item => item.GetProperty("id").GetGuid() == reservationId);
    }

    [Fact]
    public async Task Given_SignedInBuyer_When_Reserving_Then_UsesTheMemberFromTheCookie()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Cookie Seller", "reserve-cookie-seller@example.edu");
        var buyer = await factory.CreateMemberAsync("Cookie Buyer", "reserve-cookie-buyer@example.edu");
        var other = await factory.CreateMemberAsync("Cookie Other", "reserve-cookie-other@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client);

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
        var seller = await factory.CreateMemberAsync("Own Seller", "reserve-own-seller@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client);

        using var response = await seller.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/reservations", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Reservation.OwnListing", body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Given_ActiveReservation_When_BuyerCancels_Then_ReturnsOkAndCancelled()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var (buyer, reservationId) = await CreateReservationAsync(factory, "cancel");

        using var response = await PostCancelAsync(buyer.Client, reservationId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Cancelled", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Given_UnknownReservation_When_Cancelling_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var buyer = await factory.CreateMemberAsync("Unknown Buyer", "unknown-buyer@example.edu");

        using var response = await PostCancelAsync(buyer.Client, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Given_OtherBuyer_When_Cancelling_Then_ReturnsForbidden()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var (_, reservationId) = await CreateReservationAsync(factory, "other");
        var other = await factory.CreateMemberAsync("Other Buyer", "third-buyer@example.edu");

        using var response = await PostCancelAsync(other.Client, reservationId);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Given_AlreadyCancelled_When_CancellingAgain_Then_ReturnsConflict()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var (buyer, reservationId) = await CreateReservationAsync(factory, "twice");
        (await PostCancelAsync(buyer.Client, reservationId)).Dispose();

        using var response = await PostCancelAsync(buyer.Client, reservationId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---------- helpers ----------

    private static Task<HttpResponseMessage> PostCancelAsync(HttpClient client, Guid reservationId)
        => client.PostAsJsonWithCsrfAsync($"/api/v1/reservations/{reservationId}/cancel", null);

    private static async Task<(EfCoreApiFactory.TestMember Buyer, Guid ReservationId)> CreateReservationAsync(
        EfCoreApiFactory factory,
        string prefix)
    {
        var seller = await factory.CreateMemberAsync(prefix + " Seller", prefix + "-seller@example.edu");
        var buyer = await factory.CreateMemberAsync(prefix + " Buyer", prefix + "-buyer@example.edu");
        var listingId = await CreatePublishedListingAsync(seller.Client);

        using var reserved = await buyer.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/reservations", null);
        reserved.EnsureSuccessStatusCode();
        var reservationId = (await reserved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        return (buyer, reservationId);
    }

    private static async Task<Guid> CreatePublishedListingAsync(HttpClient sellerClient)
    {
        using var created = await sellerClient.PostAsJsonWithCsrfAsync("/api/v1/listings", new
        {
            title = "Calculus book",
            category = "Textbooks",
            condition = "Good",
            originalPrice = 200m,
            askingPrice = 100m,
            ageInMonths = 12
        });
        created.EnsureSuccessStatusCode();
        var listingId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using var published = await sellerClient.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/publish", null);
        published.EnsureSuccessStatusCode();
        return listingId;
    }
}
