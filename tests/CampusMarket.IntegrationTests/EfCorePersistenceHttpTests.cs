using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Infrastructure.Ef;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CampusMarket.IntegrationTests;

public sealed class EfCorePersistenceHttpTests
{
    [Fact]
    public async Task Given_EfCoreDatabase_When_CreatingReadingUpdatingAndDeletingListing_Then_PersistsCrudChanges()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal("Microsoft.EntityFrameworkCore.Sqlite", database.Database.ProviderName);
            Assert.IsType<EfMemberRepository>(scope.ServiceProvider.GetRequiredService<CampusMarket.Api.Domain.Members.IMemberRepository>());
            Assert.IsType<EfListingRepository>(scope.ServiceProvider.GetRequiredService<CampusMarket.Api.Domain.Listings.IListingRepository>());
            Assert.IsType<EfReservationRepository>(scope.ServiceProvider.GetRequiredService<CampusMarket.Api.Domain.Reservations.IReservationRepository>());
            Assert.Equal(0, await database.Members.CountAsync());
            Assert.Equal(0, await database.Listings.CountAsync());
            Assert.Equal(0, await database.Reservations.CountAsync());
        }

        using (var emptyMembers = await factory.Client.GetAsync("/api/v1/members"))
        {
            Assert.Equal(HttpStatusCode.OK, emptyMembers.StatusCode);
            Assert.Equal("[]", await emptyMembers.Content.ReadAsStringAsync());
        }

        using var createdSellerResponse = await factory.Client.PostAsJsonAsync(
            "/api/v1/members",
            new { name = "Persistence Seller", email = "seller@example.edu" });
        Assert.Equal(HttpStatusCode.Created, createdSellerResponse.StatusCode);
        var sellerBody = await createdSellerResponse.Content.ReadFromJsonAsync<JsonElement>();
        var sellerId = sellerBody.GetProperty("id").GetGuid();

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var seller = await database.Members.SingleAsync();
            Assert.Equal(sellerId, seller.Id);
            Assert.Equal("seller@example.edu", seller.Email.Value);
        }

        using var createdListingResponse = await factory.Client.PostAsJsonAsync(
            "/api/v1/listings",
            new
            {
                sellerId,
                title = "SQLite Persistence",
                category = "Textbooks",
                condition = "Good",
                originalPrice = 40.25m,
                askingPrice = 19.95m,
                ageInMonths = 11
            });
        Assert.Equal(HttpStatusCode.Created, createdListingResponse.StatusCode);
        var createdListingBody = await createdListingResponse.Content.ReadFromJsonAsync<JsonElement>();
        var listingId = createdListingBody.GetProperty("id").GetGuid();
        Assert.Equal(19.95m, createdListingBody.GetProperty("askingPrice").GetDecimal());
        Assert.Equal(40.25m, createdListingBody.GetProperty("originalPrice").GetDecimal());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var listing = await database.Listings.SingleAsync();
            Assert.Equal(listingId, listing.Id);
            Assert.Equal(sellerId, listing.SellerId);
            Assert.Equal(19.95m, listing.AskingPrice.Amount);
            Assert.Equal(40.25m, listing.OriginalPrice.Amount);
            Assert.Equal(ListingStatus.Draft, listing.Status);
        }

        using (var readListingResponse = await factory.Client.GetAsync($"/api/v1/listings/{listingId}"))
        {
            Assert.Equal(HttpStatusCode.OK, readListingResponse.StatusCode);
            var readListingBody = await readListingResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(listingId, readListingBody.GetProperty("id").GetGuid());
            Assert.Equal(19.95m, readListingBody.GetProperty("askingPrice").GetDecimal());
            Assert.Equal(40.25m, readListingBody.GetProperty("originalPrice").GetDecimal());
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(19.95m, (await database.Listings.SingleAsync()).AskingPrice.Amount);
        }

        using var updatedListingResponse = await factory.Client.PutAsJsonAsync(
            $"/api/v1/listings/{listingId}",
            new
            {
                title = "Updated SQLite Persistence",
                category = "Textbooks",
                condition = "Good",
                askingPrice = 21.37m,
                originalPrice = 45.81m,
                ageInMonths = 12
            });
        Assert.Equal(HttpStatusCode.OK, updatedListingResponse.StatusCode);
        var updatedListingBody = await updatedListingResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Updated SQLite Persistence", updatedListingBody.GetProperty("title").GetString());
        Assert.Equal(21.37m, updatedListingBody.GetProperty("askingPrice").GetDecimal());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var listing = await database.Listings.SingleAsync();
            Assert.Equal("Updated SQLite Persistence", listing.Title);
            Assert.Equal(21.37m, listing.AskingPrice.Amount);
            Assert.Equal(45.81m, listing.OriginalPrice.Amount);
        }

        using var deletedListingResponse = await factory.Client.DeleteAsync($"/api/v1/listings/{listingId}");
        Assert.Equal(HttpStatusCode.NoContent, deletedListingResponse.StatusCode);
        Assert.Equal(string.Empty, await deletedListingResponse.Content.ReadAsStringAsync());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await database.Listings.AnyAsync(listing => listing.Id == listingId));
        }

        using var missingListingResponse = await factory.Client.GetAsync($"/api/v1/listings/{listingId}");
        Assert.Equal(HttpStatusCode.NotFound, missingListingResponse.StatusCode);
        var missingListingBody = await missingListingResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Listing.NotFound", missingListingBody.GetProperty("code").GetString());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.False(await database.Listings.AnyAsync(listing => listing.Id == listingId));
        }
    }

    [Fact]
    public async Task Given_ExistingMemberEmail_When_CreatingDuplicateMember_Then_ReturnsConflictWithoutPersistingDuplicate()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        using var firstResponse = await factory.Client.PostAsJsonAsync(
            "/api/v1/members",
            new { name = "First Member", email = "same@example.edu" });
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        var firstBody = await firstResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("First Member", firstBody.GetProperty("name").GetString());
        Assert.Equal("same@example.edu", firstBody.GetProperty("email").GetString());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await database.Members.CountAsync());
        }

        using var duplicateResponse = await factory.Client.PostAsJsonAsync(
            "/api/v1/members",
            new { name = "Duplicate Member", email = "SAME@EXAMPLE.EDU" });
        Assert.Equal(HttpStatusCode.Conflict, duplicateResponse.StatusCode);
        var errorBody = await duplicateResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Member.EmailExists", errorBody.GetProperty("code").GetString());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await database.Members.CountAsync());
            Assert.Equal("First Member", (await database.Members.SingleAsync()).Name);
        }
    }

    [Fact]
    public async Task Given_DraftAndActiveListings_When_Reserving_Then_RejectsDraftAndPersistsActiveReservation()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Reservation Seller", "reservation-seller@example.edu");
        var buyerId = await CreateMemberAsync(factory.Client, "Reservation Buyer", "reservation-buyer@example.edu");
        var listingId = await CreateListingAsync(factory.Client, sellerId, "Reservation Persistence");

        using (var draftReservationResponse = await factory.Client.PostAsJsonAsync(
                   $"/api/v1/listings/{listingId}/reservations",
                   new { buyerId }))
        {
            Assert.Equal(HttpStatusCode.Conflict, draftReservationResponse.StatusCode);
            var errorBody = await draftReservationResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal("Listing.NotAvailable", errorBody.GetProperty("code").GetString());
        }

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(0, await database.Reservations.CountAsync());
            var draft = await database.Listings.SingleAsync(listing => listing.Id == listingId);
            Assert.Equal(ListingStatus.Draft, draft.Status);
            Assert.Equal(1, draft.Version);
        }

        using (var publishResponse = await factory.Client.PostAsJsonAsync(
                   $"/api/v1/listings/{listingId}/publish",
                   new { sellerId }))
        {
            Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);
            var publishBody = await publishResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(listingId, publishBody.GetProperty("id").GetGuid());
            Assert.Equal("Active", publishBody.GetProperty("status").GetString());
        }

        using var reservationResponse = await factory.Client.PostAsJsonAsync(
            $"/api/v1/listings/{listingId}/reservations",
            new { buyerId });
        Assert.Equal(HttpStatusCode.Created, reservationResponse.StatusCode);
        var reservationBody = await reservationResponse.Content.ReadFromJsonAsync<JsonElement>();
        var reservationId = reservationBody.GetProperty("id").GetGuid();
        Assert.Equal(listingId, reservationBody.GetProperty("listingId").GetGuid());
        Assert.Equal(buyerId, reservationBody.GetProperty("buyerId").GetGuid());
        Assert.Equal("Active", reservationBody.GetProperty("status").GetString());

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var reservation = await database.Reservations.SingleAsync();
            Assert.Equal(reservationId, reservation.Id);
            Assert.Equal(listingId, reservation.ListingId);
            Assert.Equal(buyerId, reservation.BuyerId);
            Assert.Equal(ReservationStatus.Active, reservation.Status);
            Assert.Equal(48, (reservation.ExpiresAt - reservation.CreatedAt).TotalHours);

            var listing = await database.Listings.SingleAsync();
            Assert.Equal(ListingStatus.Reserved, listing.Status);
            Assert.Equal(3, listing.Version);
        }
    }

    [Fact]
    public async Task Given_ActiveListing_When_ReservingConcurrently_Then_OnlyOneReservationPersists()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var sellerId = await CreateMemberAsync(factory.Client, "Race Seller", "race-seller@example.edu");
        var firstBuyerId = await CreateMemberAsync(factory.Client, "Race Buyer 1", "race-buyer-1@example.edu");
        var secondBuyerId = await CreateMemberAsync(factory.Client, "Race Buyer 2", "race-buyer-2@example.edu");
        var listingId = await CreateListingAsync(factory.Client, sellerId, "Race Listing");

        using (var publishResponse = await factory.Client.PostAsJsonAsync(
                   $"/api/v1/listings/{listingId}/publish",
                   new { sellerId }))
        {
            Assert.Equal(HttpStatusCode.OK, publishResponse.StatusCode);
        }

        var requests = new[] { firstBuyerId, secondBuyerId }
            .Select(buyerId => factory.Client.PostAsJsonAsync(
                $"/api/v1/listings/{listingId}/reservations",
                new { buyerId }))
            .ToArray();

        var responses = await Task.WhenAll(requests);

        try
        {
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
            Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Conflict);

            await using var scope = factory.Services.CreateAsyncScope();
            var database = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await database.Reservations.CountAsync());
            Assert.Equal(ListingStatus.Reserved, (await database.Listings.SingleAsync()).Status);
        }
        finally
        {
            foreach (var response in responses)
                response.Dispose();
        }
    }

    private static async Task<Guid> CreateMemberAsync(HttpClient client, string name, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/members", new { name, email });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(name, body.GetProperty("name").GetString());
        Assert.Equal(email, body.GetProperty("email").GetString());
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
                originalPrice = 40.25m,
                askingPrice = 19.95m,
                ageInMonths = 11
            });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(title, body.GetProperty("title").GetString());
        Assert.Equal("Draft", body.GetProperty("status").GetString());
        return body.GetProperty("id").GetGuid();
    }
}
