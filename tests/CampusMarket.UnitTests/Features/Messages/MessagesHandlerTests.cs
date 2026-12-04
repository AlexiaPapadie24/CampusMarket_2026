using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Messages;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Messages;

public sealed class MessagesHandlerTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 4, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task BuyerAndSeller_CanExchangeMessages_AndOnlyParticipantsSeeTheirThread()
    {
        var listings = new InMemoryListingRepository();
        var members = new InMemoryMemberRepository();
        var messages = new InMemoryMessageRepository();
        var uow = new InMemoryUnitOfWork();
        var clock = new FixedTimeProvider(BaseTime);

        var seller = TestData.NewMember("Ana Seller", "ana@campus.edu");
        var buyer1 = TestData.NewMember("Ion Buyer", "ion@campus.edu");
        var buyer2 = TestData.NewMember("Mara Buyer", "mara@campus.edu");
        await members.AddAsync(seller);
        await members.AddAsync(buyer1);
        await members.AddAsync(buyer2);

        var listing = TestData.InStatus(seller.Id, ListingStatus.Active);
        await listings.AddAsync(listing);

        var handler = new MessagesHandler(listings, members, messages, uow, clock);

        var m1 = await handler.SendAsync(listing.Id, new SendMessageRequest(buyer1.Id, null, "Merge bateria?"));
        m1.IsSuccess.Should().BeTrue();
        m1.Value.RecipientId.Should().Be(seller.Id);

        var m2 = await handler.SendAsync(listing.Id, new SendMessageRequest(seller.Id, buyer1.Id, "Da, tine 5 ore."));
        m2.IsSuccess.Should().BeTrue();

        var buyer2Feed = await handler.GetForListingAsync(listing.Id, buyer2.Id);
        buyer2Feed.IsSuccess.Should().BeTrue();
        buyer2Feed.Value.Should().BeEmpty();

        var buyer1Feed = await handler.GetForListingAsync(listing.Id, buyer1.Id);
        buyer1Feed.Value.Select(x => x.Body).Should().ContainInOrder("Merge bateria?", "Da, tine 5 ore.");
    }

    [Fact]
    public async Task SellerReplying_WithoutRecipientId_FailsValidation()
    {
        var listings = new InMemoryListingRepository();
        var members = new InMemoryMemberRepository();
        var messages = new InMemoryMessageRepository();
        var uow = new InMemoryUnitOfWork();
        var clock = new FixedTimeProvider(BaseTime);

        var seller = TestData.NewMember("Ana Seller", "ana2@campus.edu");
        await members.AddAsync(seller);

        var listing = TestData.InStatus(seller.Id, ListingStatus.Active);
        await listings.AddAsync(listing);

        var handler = new MessagesHandler(listings, members, messages, uow, clock);

        var result = await handler.SendAsync(listing.Id, new SendMessageRequest(seller.Id, null, "Salut!"));
        ResultAssert.Failed(result, ErrorType.Validation, "Message.RecipientRequired");
    }
}
