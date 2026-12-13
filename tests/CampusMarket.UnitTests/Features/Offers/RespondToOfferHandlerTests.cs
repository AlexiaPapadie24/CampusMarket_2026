using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Offers.RespondToOffer;
using CampusMarket.Api.Features.Reservations.ReserveListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Offers;

public class RespondToOfferHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid SellerId = Guid.NewGuid();

    private readonly InMemoryListingRepository _listings = new();
    private readonly InMemoryMemberRepository _members = new();
    private readonly InMemoryReservationRepository _reservations = new();
    private readonly InMemoryOfferRepository _offers = new();

    private RespondToOfferHandler Handler(IUnitOfWork? unitOfWork = null)
    {
        var clock = new FixedTimeProvider(Now);
        var reserve = new ReserveListingHandler(_listings, _members, _reservations, new InMemoryUnitOfWork(), clock);
        return new RespondToOfferHandler(_offers, _listings, reserve, unitOfWork ?? new InMemoryUnitOfWork(), clock);
    }

    // An Active listing (asking price 100) and a member who offers 70 for it.
    private async Task<(Listing Listing, Member Buyer, Offer Offer)> ArrangeAsync(string email = "buyer@campus.edu")
    {
        var listing = TestData.InStatus(SellerId, ListingStatus.Active);
        await _listings.AddAsync(listing);
        var buyer = TestData.NewMember("Buyer", email);
        await _members.AddAsync(buyer);
        var offer = Offer.Create(listing, buyer.Id, 70m, Now).Value;
        await _offers.AddAsync(offer);
        return (listing, buyer, offer);
    }

    [Fact]
    public async Task Given_PendingOffer_When_SellerAccepts_Then_ListingIsReservedForTheBuyer()
    {
        var (listing, buyer, offer) = await ArrangeAsync();

        var result = await Handler().HandleAsync(new RespondToOfferCommand(offer.Id, SellerId, OfferAnswer.Accept));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Status).Should().Be(OfferStatus.Accepted);
        (result.Value.AgreedPrice).Should().Be(70m);
        (listing.Status).Should().Be(ListingStatus.Reserved);
        var reservation = await _reservations.GetActiveByListingIdAsync(listing.Id);
        (reservation.Value.BuyerId).Should().Be(buyer.Id);
    }

    [Fact]
    public async Task Given_TwoOpenOffers_When_OneIsAccepted_Then_TheOtherIsClosed()
    {
        var (listing, _, offer) = await ArrangeAsync();
        var other = Offer.Create(listing, Guid.NewGuid(), 60m, Now).Value;
        await _offers.AddAsync(other);

        await Handler().HandleAsync(new RespondToOfferCommand(offer.Id, SellerId, OfferAnswer.Accept));

        (other.Status).Should().Be(OfferStatus.Rejected);
    }

    [Fact]
    public async Task Given_PendingOffer_When_BuyerAccepts_Then_NotYourTurnAndNothingIsReserved()
    {
        var (listing, buyer, offer) = await ArrangeAsync();

        var result = await Handler().HandleAsync(new RespondToOfferCommand(offer.Id, buyer.Id, OfferAnswer.Accept));

        ResultAssert.Failed(result, ErrorType.Conflict, "Offer.NotYourTurn");
        (listing.Status).Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_ReservationRuleFails_When_Accepting_Then_OfferStaysOpen()
    {
        // The buyer is not a known member, so ReserveListing refuses (404) and nothing changes.
        var listing = TestData.InStatus(SellerId, ListingStatus.Active);
        await _listings.AddAsync(listing);
        var offer = Offer.Create(listing, Guid.NewGuid(), 70m, Now).Value;
        await _offers.AddAsync(offer);

        var result = await Handler().HandleAsync(new RespondToOfferCommand(offer.Id, SellerId, OfferAnswer.Accept));

        (result.IsSuccess).Should().BeFalse();
        (offer.Status).Should().Be(OfferStatus.Pending);
        (listing.Status).Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_PendingOffer_When_SellerCounters_Then_WaitsForTheBuyer()
    {
        var (_, buyer, offer) = await ArrangeAsync();

        var result = await Handler().HandleAsync(new RespondToOfferCommand(offer.Id, SellerId, OfferAnswer.Counter, 85m));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Status).Should().Be(OfferStatus.Countered);
        (result.Value.CounterAmount).Should().Be(85m);
        (result.Value.WaitingFor).Should().Be(buyer.Id);
    }

    [Fact]
    public async Task Given_CounterWithoutAmount_When_Countering_Then_ReturnsCounterOutOfRange()
    {
        var (_, _, offer) = await ArrangeAsync();

        var result = await Handler().HandleAsync(new RespondToOfferCommand(offer.Id, SellerId, OfferAnswer.Counter));

        ResultAssert.Failed(result, ErrorType.Validation, "Offer.CounterOutOfRange");
    }

    [Fact]
    public async Task Given_ListingWasDeleted_When_Countering_Then_ReturnsNotFound()
    {
        var (listing, _, offer) = await ArrangeAsync();
        await _listings.DeleteAsync(listing.Id);

        var result = await Handler().HandleAsync(new RespondToOfferCommand(offer.Id, SellerId, OfferAnswer.Counter, 85m));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task Given_CounteredOffer_When_BuyerRejects_Then_Rejected()
    {
        var (_, buyer, offer) = await ArrangeAsync();
        offer.Counter(SellerId, 85m, 100m, Now);

        var result = await Handler().HandleAsync(new RespondToOfferCommand(offer.Id, buyer.Id, OfferAnswer.Reject));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Status).Should().Be(OfferStatus.Rejected);
        (result.Value.WaitingFor).Should().BeNull();
    }

    [Fact]
    public async Task Given_UnknownOffer_When_Answering_Then_ReturnsNotFound()
    {
        var result = await Handler().HandleAsync(new RespondToOfferCommand(Guid.NewGuid(), SellerId, OfferAnswer.Reject));

        ResultAssert.Failed(result, ErrorType.NotFound, "Offer.NotFound");
    }

    [Fact]
    public async Task Given_SaveFails_When_Answering_Then_ReturnsTheSaveError()
    {
        var (_, _, offer) = await ArrangeAsync();
        var error = Error.Conflict("Db.Failed", "Save failed.");

        var result = await Handler(new FailingUnitOfWork(error))
            .HandleAsync(new RespondToOfferCommand(offer.Id, SellerId, OfferAnswer.Reject));

        ResultAssert.Failed(result, ErrorType.Conflict, "Db.Failed");
    }
}
