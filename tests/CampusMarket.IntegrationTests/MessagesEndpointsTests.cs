using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>HTTP integration tests for buyer-seller chat on /api/v1/listings/{id}/messages.</summary>
public sealed class MessagesEndpointsTests
{
    [Fact]
    public async Task Given_BuyerAndSeller_When_ExchangingMessages_Then_PersistsAndReturnsConversation()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller Maria", "seller-chat@example.edu");
        var buyer = await factory.CreateMemberAsync("Buyer Andrei", "buyer-chat@example.edu");
        var listingId = await CreateListingAsync(seller.Client);

        using var send1 = await buyer.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/messages", new
        {
            senderId = seller.Id,
            body = "Buna! Ne putem vedea in Copou?"
        });
        Assert.Equal(HttpStatusCode.Created, send1.StatusCode);
        var firstMessage = await send1.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(buyer.Id, firstMessage.GetProperty("senderId").GetGuid());

        using var send2 = await seller.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/messages", new
        {
            recipientId = buyer.Id,
            body = "Sigur, maine la 14:00 la corp A."
        });
        Assert.Equal(HttpStatusCode.Created, send2.StatusCode);

        using var getRes = await buyer.Client.GetAsync(
            $"/api/v1/listings/{listingId}/messages");
        Assert.Equal(HttpStatusCode.OK, getRes.StatusCode);

        var messages = await getRes.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, messages.GetArrayLength());
        Assert.Equal("Buna! Ne putem vedea in Copou?", messages[0].GetProperty("body").GetString());
        Assert.Equal("Sigur, maine la 14:00 la corp A.", messages[1].GetProperty("body").GetString());

        using var buyerConversationsResponse = await buyer.Client.GetAsync("/api/v1/messages/conversations");
        Assert.Equal(HttpStatusCode.OK, buyerConversationsResponse.StatusCode);
        var buyerConversations = await buyerConversationsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(seller.Id, buyerConversations[0].GetProperty("otherMemberId").GetGuid());
        Assert.Equal(1, buyerConversations[0].GetProperty("unreadCount").GetInt32());

        using var conversationsResponse = await seller.Client.GetAsync("/api/v1/messages/conversations");
        Assert.Equal(HttpStatusCode.OK, conversationsResponse.StatusCode);
        var conversations = await conversationsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Single(conversations.EnumerateArray());
        var conversation = conversations[0];
        Assert.Equal("Manual Fizica", conversation.GetProperty("listingTitle").GetString());
        Assert.Equal(buyer.Id, conversation.GetProperty("otherMemberId").GetGuid());
        Assert.Equal(1, conversation.GetProperty("unreadCount").GetInt32());

        using var markRead = await seller.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/messages/conversations/{listingId}/{buyer.Id}/read",
            null);
        Assert.Equal(HttpStatusCode.NoContent, markRead.StatusCode);

        using var refreshedConversations = await seller.Client.GetAsync("/api/v1/messages/conversations");
        Assert.Equal(HttpStatusCode.OK, refreshedConversations.StatusCode);
        var refreshed = await refreshedConversations.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(0, refreshed[0].GetProperty("unreadCount").GetInt32());

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<CampusMarket.Api.Infrastructure.Ef.AppDbContext>();
        var readAt = await database.Messages
            .Where(message => message.ListingId == listingId && message.RecipientId == seller.Id)
            .Select(message => message.ReadAt)
            .SingleAsync();
        Assert.NotNull(readAt);
    }

    [Fact]
    public async Task Given_TwoBuyersMessagingOneListing_When_GettingMessages_Then_ReturnsOnlyCurrentBuyersConversation()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller Privacy", "seller-message-filter@example.edu");
        var firstBuyer = await factory.CreateMemberAsync("Buyer One", "buyer-one-message-filter@example.edu");
        var secondBuyer = await factory.CreateMemberAsync("Buyer Two", "buyer-two-message-filter@example.edu");
        var listingId = await CreateListingAsync(seller.Client);

        using var firstMessage = await firstBuyer.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/messages",
            new { body = "First buyer's private conversation." });
        using var secondMessage = await secondBuyer.Client.PostAsJsonWithCsrfAsync(
            $"/api/v1/listings/{listingId}/messages",
            new { body = "Second buyer's private conversation." });
        Assert.Equal(HttpStatusCode.Created, firstMessage.StatusCode);
        Assert.Equal(HttpStatusCode.Created, secondMessage.StatusCode);

        using var response = await firstBuyer.Client.GetAsync($"/api/v1/listings/{listingId}/messages");

        var responseBody = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK,
            $"Expected 200 OK, received {(int)response.StatusCode}: {responseBody}");
        using var messagesDocument = JsonDocument.Parse(responseBody);
        var messages = messagesDocument.RootElement;
        var message = Assert.Single(messages.EnumerateArray());
        Assert.Equal(firstBuyer.Id, message.GetProperty("senderId").GetGuid());
        Assert.Equal("First buyer's private conversation.", message.GetProperty("body").GetString());
    }

    [Fact]
    public async Task Given_EmptyMessage_When_Posting_Then_ReturnsBadRequest()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var seller = await factory.CreateMemberAsync("Seller Two", "seller2-chat@example.edu");
        var buyer = await factory.CreateMemberAsync("Buyer Two", "buyer2-chat@example.edu");
        var listingId = await CreateListingAsync(seller.Client);

        using var response = await buyer.Client.PostAsJsonWithCsrfAsync($"/api/v1/listings/{listingId}/messages", new
        {
            body = "   "
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Given_UnauthenticatedClient_When_AccessingMessages_Then_RequiresAuthentication()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        var listingId = Guid.NewGuid();

        using var getResponse = await factory.Client.GetAsync($"/api/v1/listings/{listingId}/messages");
        Assert.Equal(HttpStatusCode.Unauthorized, getResponse.StatusCode);

        using var conversationsResponse = await factory.Client.GetAsync("/api/v1/messages/conversations");
        Assert.Equal(HttpStatusCode.Unauthorized, conversationsResponse.StatusCode);

        using var markReadResponse = await factory.Client.PostAsync(
            $"/api/v1/messages/conversations/{listingId}/{Guid.NewGuid()}/read",
            null);
        Assert.Equal(HttpStatusCode.Unauthorized, markReadResponse.StatusCode);

        using var sendResponse = await factory.Client.PostAsJsonAsync(
            $"/api/v1/listings/{listingId}/messages",
            new { body = "Hello" });
        Assert.Equal(HttpStatusCode.Unauthorized, sendResponse.StatusCode);
    }

    [Fact]
    public async Task GivenExistingEnsureCreatedDatabase_WhenMigrating_ThenAddsMessagesAndKeepsMembers()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();
        await factory.CreateMemberAsync("Existing Member", "existing-member@example.edu");

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<CampusMarket.Api.Infrastructure.Ef.AppDbContext>();
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "Messages";""");
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "AspNetRoleClaims";""");
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "AspNetUserClaims";""");
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "AspNetUserLogins";""");
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "AspNetUserRoles";""");
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "AspNetUserTokens";""");
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "AspNetRoles";""");
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "AspNetUsers";""");
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "__EFMigrationsHistory";""");

        var initializer = new CampusMarket.Api.Infrastructure.Ef.EfDatabaseInitializer(
            factory.Services.GetRequiredService<IServiceScopeFactory>());
        await initializer.StartAsync(CancellationToken.None);

        Assert.Equal(1, await database.Members.CountAsync());
        Assert.Empty(await database.Messages.ToListAsync());
        Assert.Equal(5, (await database.Database.GetAppliedMigrationsAsync()).Count()); // + AddOffers
    }

    [Fact]
    public async Task GivenExistingMessagesTableWithoutReadAt_WhenMigrating_ThenAddsReadAtColumn()
    {
        await using var factory = await EfCoreApiFactory.CreateAsync();

        await using var scope = factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<CampusMarket.Api.Infrastructure.Ef.AppDbContext>();
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "Messages";""");
        await database.Database.ExecuteSqlRawAsync(
            """
            CREATE TABLE "Messages" (
                "Id" TEXT NOT NULL CONSTRAINT "PK_Messages" PRIMARY KEY,
                "ListingId" TEXT NOT NULL,
                "SenderId" TEXT NOT NULL,
                "RecipientId" TEXT NOT NULL,
                "Body" TEXT NOT NULL,
                "SentAt" TEXT NOT NULL
            );
            """);
        await database.Database.ExecuteSqlRawAsync("""DROP TABLE "__EFMigrationsHistory";""");

        var initializer = new CampusMarket.Api.Infrastructure.Ef.EfDatabaseInitializer(
            factory.Services.GetRequiredService<IServiceScopeFactory>());
        await initializer.StartAsync(CancellationToken.None);

        await database.Database.OpenConnectionAsync();
        try
        {
            await using var command = database.Database.GetDbConnection().CreateCommand();
            command.CommandText = """PRAGMA table_info("Messages");""";
            await using var reader = await command.ExecuteReaderAsync();
            var columns = new List<string>();
            while (await reader.ReadAsync())
                columns.Add(reader.GetString(1));

            Assert.Contains("ReadAt", columns);
        }
        finally
        {
            await database.Database.CloseConnectionAsync();
        }
    }

    private static async Task<Guid> CreateListingAsync(HttpClient client)
    {
        using var response = await client.PostAsJsonWithCsrfAsync("/api/v1/listings", new
        {
            title = "Manual Fizica",
            category = "Textbooks",
            condition = "Good",
            originalPrice = 100m,
            askingPrice = 50m,
            ageInMonths = 6
        });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }
}
