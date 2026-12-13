using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.Messages;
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
    public async Task SendAsync_ReturnsNotFound_WhenListingDoesNotExist()
    {
        var handler = CreateHandler(
            new InMemoryListingRepository(),
            new InMemoryMemberRepository(),
            new InMemoryMessageRepository());

        var result = await handler.SendAsync(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new SendMessageRequest(null, "Is this still available?"));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task SendAsync_ReturnsNotFound_WhenSenderDoesNotExist()
    {
        var listings = new InMemoryListingRepository();
        var seller = TestData.NewMember("Seller", "seller-missing-sender@campus.edu");
        var listing = TestData.InStatus(seller.Id, ListingStatus.Active);
        await listings.AddAsync(listing);
        var handler = CreateHandler(listings, new InMemoryMemberRepository(), new InMemoryMessageRepository());

        var result = await handler.SendAsync(
            listing.Id,
            Guid.NewGuid(),
            new SendMessageRequest(null, "Is this still available?"));

        ResultAssert.Failed(result, ErrorType.NotFound, "Message.SenderNotFound");
    }

    [Fact]
    public async Task SendAsync_ReturnsNotFound_WhenRecipientDoesNotExist()
    {
        var listings = new InMemoryListingRepository();
        var members = new InMemoryMemberRepository();
        var seller = TestData.NewMember("Seller", "seller-missing-recipient@campus.edu");
        await members.AddAsync(seller);
        var listing = TestData.InStatus(seller.Id, ListingStatus.Active);
        await listings.AddAsync(listing);
        var handler = CreateHandler(listings, members, new InMemoryMessageRepository());

        var result = await handler.SendAsync(
            listing.Id,
            seller.Id,
            new SendMessageRequest(Guid.NewGuid(), "Reply"));

        ResultAssert.Failed(result, ErrorType.NotFound, "Message.RecipientNotFound");
    }

    [Fact]
    public async Task SendAsync_ReturnsValidation_WhenMessageBodyIsEmpty()
    {
        var listings = new InMemoryListingRepository();
        var members = new InMemoryMemberRepository();
        var seller = TestData.NewMember("Seller", "seller-empty-message@campus.edu");
        var buyer = TestData.NewMember("Buyer", "buyer-empty-message@campus.edu");
        await members.AddAsync(seller);
        await members.AddAsync(buyer);
        var listing = TestData.InStatus(seller.Id, ListingStatus.Active);
        await listings.AddAsync(listing);
        var handler = CreateHandler(listings, members, new InMemoryMessageRepository());

        var result = await handler.SendAsync(
            listing.Id,
            buyer.Id,
            new SendMessageRequest(null, "  "));

        ResultAssert.Failed(result, ErrorType.Validation, "Message.Empty");
    }

    [Fact]
    public async Task SendAsync_ReturnsSaveError_WhenUnitOfWorkFails()
    {
        var listings = new InMemoryListingRepository();
        var members = new InMemoryMemberRepository();
        var seller = TestData.NewMember("Seller", "seller-save-error@campus.edu");
        var buyer = TestData.NewMember("Buyer", "buyer-save-error@campus.edu");
        await members.AddAsync(seller);
        await members.AddAsync(buyer);
        var listing = TestData.InStatus(seller.Id, ListingStatus.Active);
        await listings.AddAsync(listing);
        var saveError = Error.Conflict("Persistence.Conflict", "The commit failed.");
        var handler = new MessagesHandler(
            listings,
            members,
            new InMemoryMessageRepository(),
            new FailingUnitOfWork(saveError),
            new FixedTimeProvider(BaseTime));

        var result = await handler.SendAsync(
            listing.Id,
            buyer.Id,
            new SendMessageRequest(null, "Question"));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }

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

        var m1 = await handler.SendAsync(listing.Id, buyer1.Id, new SendMessageRequest(null, "Merge bateria?"));
        m1.IsSuccess.Should().BeTrue();
        m1.Value.RecipientId.Should().Be(seller.Id);

        var m2 = await handler.SendAsync(listing.Id, seller.Id, new SendMessageRequest(buyer1.Id, "Da, tine 5 ore."));
        m2.IsSuccess.Should().BeTrue();

        var m3 = await handler.SendAsync(listing.Id, buyer2.Id, new SendMessageRequest(null, "Question from another buyer."));
        m3.IsSuccess.Should().BeTrue();

        var buyer2Feed = await handler.GetForListingAsync(listing.Id, buyer2.Id);
        buyer2Feed.IsSuccess.Should().BeTrue();
        buyer2Feed.Value.Select(message => message.Body).Should().ContainSingle()
            .Which.Should().Be("Question from another buyer.");

        var buyer1Feed = await handler.GetForListingAsync(listing.Id, buyer1.Id);
        buyer1Feed.Value.Select(x => x.Body).Should().ContainInOrder("Merge bateria?", "Da, tine 5 ore.");
        buyer1Feed.Value.Should().HaveCount(2);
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

        var result = await handler.SendAsync(listing.Id, seller.Id, new SendMessageRequest(null, "Salut!"));
        ResultAssert.Failed(result, ErrorType.Validation, "Message.RecipientRequired");
    }

    [Fact]
    public async Task GetForListingAsync_ReturnsNotFound_WhenListingDoesNotExist()
    {
        var handler = CreateHandler(
            new InMemoryListingRepository(),
            new InMemoryMemberRepository(),
            new InMemoryMessageRepository());

        var result = await handler.GetForListingAsync(Guid.NewGuid(), Guid.NewGuid());

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task GetForListingAsync_ReturnsValidation_WhenMemberIsMissing()
    {
        var listings = new InMemoryListingRepository();
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        await listings.AddAsync(listing);
        var handler = CreateHandler(listings, new InMemoryMemberRepository(), new InMemoryMessageRepository());

        var result = await handler.GetForListingAsync(listing.Id, Guid.Empty);

        ResultAssert.Failed(result, ErrorType.Validation, "Message.MemberRequired");
    }

    [Fact]
    public async Task GetConversationsAsync_ReturnsValidation_WhenMemberIsMissing()
    {
        var handler = CreateHandler(
            new InMemoryListingRepository(),
            new InMemoryMemberRepository(),
            new InMemoryMessageRepository());

        var result = await handler.GetConversationsAsync(Guid.Empty);

        ResultAssert.Failed(result, ErrorType.Validation, "Message.MemberRequired");
    }

    [Fact]
    public async Task GetConversationsAsync_ReturnsNotFound_WhenListingForMessageIsMissing()
    {
        var members = new InMemoryMemberRepository();
        var sender = TestData.NewMember("Sender", "conversation-missing-listing-sender@campus.edu");
        var recipient = TestData.NewMember("Recipient", "conversation-missing-listing-recipient@campus.edu");
        await members.AddAsync(sender);
        await members.AddAsync(recipient);
        var message = NewMessage(Guid.NewGuid(), sender.Id, recipient.Id, "Question");
        var messages = new InMemoryMessageRepository();
        await messages.AddAsync(message);
        var handler = CreateHandler(new InMemoryListingRepository(), members, messages);

        var result = await handler.GetConversationsAsync(sender.Id);

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task GetConversationsAsync_ReturnsNotFound_WhenOtherMemberIsMissing()
    {
        var listings = new InMemoryListingRepository();
        var sender = TestData.NewMember("Sender", "conversation-missing-member-sender@campus.edu");
        var listing = TestData.InStatus(sender.Id, ListingStatus.Active);
        await listings.AddAsync(listing);
        var messages = new InMemoryMessageRepository();
        await messages.AddAsync(NewMessage(listing.Id, sender.Id, Guid.NewGuid(), "Question"));
        var handler = CreateHandler(listings, new InMemoryMemberRepository(), messages);

        var result = await handler.GetConversationsAsync(sender.Id);

        ResultAssert.Failed(result, ErrorType.NotFound, "Member.NotFound");
    }

    [Fact]
    public async Task GetConversationsAsync_OrdersConversationsByLatestMessage()
    {
        var listings = new InMemoryListingRepository();
        var members = new InMemoryMemberRepository();
        var messages = new InMemoryMessageRepository();
        var seller = TestData.NewMember("Seller", "conversation-order-seller@campus.edu");
        var firstBuyer = TestData.NewMember("First buyer", "conversation-order-first@campus.edu");
        var secondBuyer = TestData.NewMember("Second buyer", "conversation-order-second@campus.edu");
        await members.AddAsync(seller);
        await members.AddAsync(firstBuyer);
        await members.AddAsync(secondBuyer);
        var firstListing = TestData.InStatus(seller.Id, ListingStatus.Active);
        var secondListing = TestData.InStatus(seller.Id, ListingStatus.Active);
        await listings.AddAsync(firstListing);
        await listings.AddAsync(secondListing);
        await messages.AddAsync(NewMessage(
            firstListing.Id,
            firstBuyer.Id,
            seller.Id,
            "Older message",
            BaseTime));
        await messages.AddAsync(NewMessage(
            secondListing.Id,
            secondBuyer.Id,
            seller.Id,
            "Newer message",
            BaseTime.AddMinutes(1)));
        var handler = CreateHandler(listings, members, messages);

        var result = await handler.GetConversationsAsync(seller.Id);

        result.IsSuccess.Should().BeTrue();
        result.Value.Select(conversation => conversation.LastMessage).Should()
            .ContainInOrder("Newer message", "Older message");
    }

    [Fact]
    public async Task Conversations_GroupByBuyer_AndMarkOnlyTheOpenedThreadAsRead()
    {
        var listings = new InMemoryListingRepository();
        var members = new InMemoryMemberRepository();
        var messages = new InMemoryMessageRepository();
        var seller = TestData.NewMember("Ana Seller", "ana-inbox@campus.edu");
        var buyer1 = TestData.NewMember("Ion Buyer", "ion-inbox@campus.edu");
        var buyer2 = TestData.NewMember("Mara Buyer", "mara-inbox@campus.edu");
        await members.AddAsync(seller);
        await members.AddAsync(buyer1);
        await members.AddAsync(buyer2);

        var listing = TestData.InStatus(seller.Id, ListingStatus.Active);
        await listings.AddAsync(listing);

        var handler = new MessagesHandler(
            listings,
            members,
            messages,
            new InMemoryUnitOfWork(),
            new FixedTimeProvider(BaseTime));

        (await handler.SendAsync(listing.Id, buyer1.Id, new SendMessageRequest(null, "Question one"))).IsSuccess.Should().BeTrue();
        (await handler.SendAsync(listing.Id, buyer2.Id, new SendMessageRequest(null, "Question two"))).IsSuccess.Should().BeTrue();
        (await handler.SendAsync(listing.Id, seller.Id, new SendMessageRequest(buyer1.Id, "Answer one"))).IsSuccess.Should().BeTrue();

        var inbox = await handler.GetConversationsAsync(seller.Id);
        inbox.IsSuccess.Should().BeTrue();
        inbox.Value.Should().HaveCount(2);
        inbox.Value.Single(conversation => conversation.OtherMemberId == buyer1.Id).UnreadCount.Should().Be(1);
        inbox.Value.Single(conversation => conversation.OtherMemberId == buyer2.Id).UnreadCount.Should().Be(1);

        var marked = await handler.MarkConversationReadAsync(listing.Id, seller.Id, buyer1.Id);
        marked.IsSuccess.Should().BeTrue();

        var refreshedInbox = await handler.GetConversationsAsync(seller.Id);
        refreshedInbox.Value.Single(conversation => conversation.OtherMemberId == buyer1.Id).UnreadCount.Should().Be(0);
        refreshedInbox.Value.Single(conversation => conversation.OtherMemberId == buyer2.Id).UnreadCount.Should().Be(1);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task MarkConversationReadAsync_ReturnsValidation_WhenParticipantsAreInvalid(
        bool emptyMemberId,
        bool emptyOtherMemberId)
    {
        var handler = CreateHandler(
            new InMemoryListingRepository(),
            new InMemoryMemberRepository(),
            new InMemoryMessageRepository());
        var memberId = emptyMemberId ? Guid.Empty : Guid.NewGuid();
        var otherMemberId = emptyOtherMemberId ? Guid.Empty : Guid.NewGuid();
        if (!emptyMemberId && !emptyOtherMemberId)
            otherMemberId = memberId;

        var result = await handler.MarkConversationReadAsync(Guid.NewGuid(), memberId, otherMemberId);

        ResultAssert.Failed(result, ErrorType.Validation, "Message.ConversationParticipantRequired");
    }

    [Fact]
    public async Task MarkConversationReadAsync_ReturnsNotFound_WhenListingDoesNotExist()
    {
        var handler = CreateHandler(
            new InMemoryListingRepository(),
            new InMemoryMemberRepository(),
            new InMemoryMessageRepository());

        var result = await handler.MarkConversationReadAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task MarkConversationReadAsync_ReturnsNotFound_WhenConversationDoesNotExist()
    {
        var listings = new InMemoryListingRepository();
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        await listings.AddAsync(listing);
        var handler = CreateHandler(listings, new InMemoryMemberRepository(), new InMemoryMessageRepository());

        var result = await handler.MarkConversationReadAsync(listing.Id, Guid.NewGuid(), Guid.NewGuid());

        ResultAssert.Failed(result, ErrorType.NotFound, "Message.ConversationNotFound");
    }

    [Fact]
    public async Task MarkConversationReadAsync_ReturnsSaveError_WhenUnitOfWorkFails()
    {
        var listings = new InMemoryListingRepository();
        var sender = TestData.NewMember("Sender", "mark-read-save-sender@campus.edu");
        var recipient = TestData.NewMember("Recipient", "mark-read-save-recipient@campus.edu");
        var listing = TestData.InStatus(sender.Id, ListingStatus.Active);
        await listings.AddAsync(listing);
        var messages = new InMemoryMessageRepository();
        await messages.AddAsync(NewMessage(listing.Id, sender.Id, recipient.Id, "Question"));
        var saveError = Error.Conflict("Persistence.Conflict", "The commit failed.");
        var handler = new MessagesHandler(
            listings,
            new InMemoryMemberRepository(),
            messages,
            new FailingUnitOfWork(saveError),
            new FixedTimeProvider(BaseTime));

        var result = await handler.MarkConversationReadAsync(listing.Id, recipient.Id, sender.Id);

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }

    private static MessagesHandler CreateHandler(
        IListingRepository listings,
        IMemberRepository members,
        IMessageRepository messages)
        => new(listings, members, messages, new InMemoryUnitOfWork(), new FixedTimeProvider(BaseTime));

    private static Message NewMessage(
        Guid listingId,
        Guid senderId,
        Guid recipientId,
        string body,
        DateTimeOffset? sentAt = null)
        => Message.Create(listingId, senderId, recipientId, body, sentAt ?? BaseTime).Value;
}
