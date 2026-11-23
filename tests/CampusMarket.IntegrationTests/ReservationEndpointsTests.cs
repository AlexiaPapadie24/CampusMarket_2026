using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>HTTP tests for GET /members/{id}/reservations and POST /reservations/{id}/cancel.</summary>
public sealed class ReservationEndpointsTests
{
    [Fact]
    public async Task Given_UnknownMember_When_GettingReservations_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await factory.Client.GetAsync($"/api/v1/members/{Guid.NewGuid()}/reservations");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Given_MemberWithoutReservations_When_GettingReservations_Then_ReturnsEmptyList()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var memberId = await CreateMemberAsync(factory.Client, "Empty Buyer", "empty-buyer@example.edu");

        using var response = await factory.Client.GetAsync($"/api/v1/members/{memberId}/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, body.GetArrayLength());
    }

    [Fact]
    public async Task Given_ReservedListing_When_GettingReservations_Then_ReturnsTheReservation()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var (reservationId, buyerId) = await CreateReservationAsync(factory.Client, "get");

        using var response = await factory.Client.GetAsync($"/api/v1/members/{buyerId}/reservations");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, body.GetArrayLength());
        Assert.Equal(reservationId, body[0].GetProperty("id").GetGuid());
        Assert.Equal("Active", body[0].GetProperty("status").GetString());
    }

    [Fact]
    public async Task Given_ActiveReservation_When_BuyerCancels_Then_ReturnsOkAndCancelled()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var (reservationId, buyerId) = await CreateReservationAsync(factory.Client, "cancel");

        using var response = await PostCancelAsync(factory.Client, reservationId, buyerId);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Cancelled", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Given_UnknownReservation_When_Cancelling_Then_ReturnsNotFound()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var response = await PostCancelAsync(factory.Client, Guid.NewGuid(), Guid.NewGuid());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Given_OtherBuyer_When_Cancelling_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var (reservationId, _) = await CreateReservationAsync(factory.Client, "other");

        using var response = await PostCancelAsync(factory.Client, reservationId, Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Given_AlreadyCancelled_When_CancellingAgain_Then_ReturnsConflict()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var (reservationId, buyerId) = await CreateReservationAsync(factory.Client, "twice");
        (await PostCancelAsync(factory.Client, reservationId, buyerId)).Dispose();

        using var response = await PostCancelAsync(factory.Client, reservationId, buyerId);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---------- helpers ----------

    private static Task<HttpResponseMessage> PostCancelAsync(HttpClient client, Guid reservationId, Guid buyerId)
        => client.PostAsJsonAsync($"/api/v1/reservations/{reservationId}/cancel", new { buyerId });

    private static async Task<Guid> CreateMemberAsync(HttpClient client, string name, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/members", new { name, email });
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("id").GetGuid();
    }

    private static async Task<(Guid ReservationId, Guid BuyerId)> CreateReservationAsync(HttpClient client, string prefix)
    {
        var sellerId = await CreateMemberAsync(client, prefix + " Seller", prefix + "-seller@example.edu");
        var buyerId = await CreateMemberAsync(client, prefix + " Buyer", prefix + "-buyer@example.edu");

        using var created = await client.PostAsJsonAsync("/api/v1/listings", new
        {
            sellerId,
            title = "Calculus book",
            category = "Textbooks",
            condition = "Good",
            originalPrice = 200m,
            askingPrice = 100m,
            ageInMonths = 12
        });
        created.EnsureSuccessStatusCode();
        var listingId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        using var published = await client.PostAsJsonAsync($"/api/v1/listings/{listingId}/publish", new { sellerId });
        published.EnsureSuccessStatusCode();

        using var reserved = await client.PostAsJsonAsync($"/api/v1/listings/{listingId}/reservations", new { buyerId });
        reserved.EnsureSuccessStatusCode();
        var reservationId = (await reserved.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        return (reservationId, buyerId);
    }
}
