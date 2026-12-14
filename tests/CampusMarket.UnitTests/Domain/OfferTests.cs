using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Domain;

public class OfferTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid SellerId = Guid.NewGuid();
    private static readonly Guid BuyerId = Guid.NewGuid();

    private static Listing ActiveListing() => TestData.InStatus(SellerId, ListingStatus.Active); // asking price 100

    private static Offer NewOffer(decimal amount = 70m) => Offer.Create(ActiveListing(), BuyerId, amount, Now).Value;

    // ---------- Create ----------

    [Fact]
    public void Given_ActiveListing_When_Creating_Then_OfferIsPendingAndWaitsForTheSeller()
    {
        var listing = ActiveListing();

        var offer = Offer.Create(listing, BuyerId, 70m, Now);

        (offer.IsSuccess).Should().BeTrue();
        (offer.Value.Status).Should().Be(OfferStatus.Pending);
        (offer.Value.ListingId).Should().Be(listing.Id);
        (offer.Value.SellerId).Should().Be(SellerId);
        (offer.Value.WaitingFor).Should().Be(SellerId);
        (offer.Value.IsOpen).Should().BeTrue();
        (offer.Value.AgreedPrice).Should().BeNull();
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public void Given_ListingNotOnTheBoard_When_Creating_Then_FailsWithListingNotActive(ListingStatus status)
    {
        var result = Offer.Create(TestData.InStatus(SellerId, status), BuyerId, 70m, Now);

        ResultAssert.Failed(result, ErrorType.Conflict, "Offer.ListingNotActive");
    }

    [Fact]
    public void Given_SellerOwnListing_When_Creating_Then_FailsWithOwnListing()
    {
        var result = Offer.Create(ActiveListing(), SellerId, 70m, Now);

        ResultAssert.Failed(result, ErrorType.Validation, "Offer.OwnListing");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Given_ZeroOrNegativeAmount_When_Creating_Then_FailsWithAmountInvalid(decimal amount)
    {
        var result = Offer.Create(ActiveListing(), BuyerId, amount, Now);

        ResultAssert.Failed(result, ErrorType.Validation, "Offer.AmountInvalid");
    }

    [Theory]
    [InlineData(100)]
    [InlineData(150)]
    public void Given_AmountNotBelowAskingPrice_When_Creating_Then_FailsWithNotBelowAskingPrice(decimal amount)
    {
        var result = Offer.Create(ActiveListing(), BuyerId, amount, Now);

        ResultAssert.Failed(result, ErrorType.Validation, "Offer.NotBelowAskingPrice");
    }

    // ---------- Turns ----------

    [Fact]
    public void Given_PendingOffer_When_SellerAccepts_Then_AgreedPriceIsTheOffer()
    {
        var offer = NewOffer(70m);

        var result = offer.Accept(SellerId, Now);

        (result.IsSuccess).Should().BeTrue();
        (offer.Status).Should().Be(OfferStatus.Accepted);
        (offer.AgreedPrice).Should().Be(70m);
        (offer.IsOpen).Should().BeFalse();
    }

    [Fact]
    public void Given_PendingOffer_When_BuyerAccepts_Then_FailsBecauseItIsTheSellersTurn()
    {
        var result = NewOffer().Accept(BuyerId, Now);

        ResultAssert.Failed(result, ErrorType.Conflict, "Offer.NotYourTurn");
    }

    [Fact]
    public void Given_Offer_When_AnotherMemberAnswers_Then_FailsWithNotParticipant()
    {
        var result = NewOffer().Accept(Guid.NewGuid(), Now);

        ResultAssert.Failed(result, ErrorType.Forbidden, "Offer.NotParticipant");
    }

    [Fact]
    public void Given_PendingOffer_When_SellerCounters_Then_WaitsForTheBuyer()
    {
        var offer = NewOffer(70m);

        var result = offer.Counter(SellerId, 85m, askingPrice: 100m, Now);

        (result.IsSuccess).Should().BeTrue();
        (offer.Status).Should().Be(OfferStatus.Countered);
        (offer.CounterAmount).Should().Be(85m);
        (offer.WaitingFor).Should().Be(BuyerId);
    }

    [Theory]
    [InlineData(70)]
    [InlineData(60)]
    [InlineData(100)]
    public void Given_CounterOutsideTheRange_When_Countering_Then_Fails(decimal counter)
    {
        var offer = NewOffer(70m);

        var result = offer.Counter(SellerId, counter, askingPrice: 100m, Now);

        ResultAssert.Failed(result, ErrorType.Validation, "Offer.CounterOutOfRange");
        (offer.Status).Should().Be(OfferStatus.Pending);
    }

    [Fact]
    public void Given_CounteredOffer_When_BuyerAccepts_Then_AgreedPriceIsTheCounter()
    {
        var offer = NewOffer(70m);
        offer.Counter(SellerId, 85m, 100m, Now);

        var result = offer.Accept(BuyerId, Now);

        (result.IsSuccess).Should().BeTrue();
        (offer.AgreedPrice).Should().Be(85m);
    }

    [Fact]
    public void Given_CounteredOffer_When_BuyerCountersBack_Then_OnlyTheSellerCounters()
    {
        var offer = NewOffer(70m);
        offer.Counter(SellerId, 85m, 100m, Now);

        var result = offer.Counter(BuyerId, 80m, 100m, Now);

        ResultAssert.Failed(result, ErrorType.Validation, "Offer.OnlySellerCounters");
    }

    [Fact]
    public void Given_PendingOffer_When_BuyerWithdraws_Then_Rejected()
    {
        var offer = NewOffer();

        var result = offer.Reject(BuyerId, Now);

        (result.IsSuccess).Should().BeTrue();
        (offer.Status).Should().Be(OfferStatus.Rejected);
    }

    [Fact]
    public void Given_CounteredOffer_When_SellerRejects_Then_FailsBecauseItIsTheBuyersTurn()
    {
        var offer = NewOffer(70m);
        offer.Counter(SellerId, 85m, 100m, Now);

        var result = offer.Reject(SellerId, Now);

        ResultAssert.Failed(result, ErrorType.Conflict, "Offer.NotYourTurn");
    }

    [Fact]
    public void Given_ClosedOffer_When_Answering_Then_FailsWithClosed()
    {
        var offer = NewOffer();
        offer.Reject(SellerId, Now);

        var result = offer.Accept(SellerId, Now);

        ResultAssert.Failed(result, ErrorType.Conflict, "Offer.Closed");
    }

    [Fact]
    public void Given_OpenOffer_When_Closing_Then_RejectedAndClosingAgainChangesNothing()
    {
        var offer = NewOffer();
        var later = Now.AddMinutes(5);

        offer.Close(later);
        offer.Close(later.AddMinutes(5));

        (offer.Status).Should().Be(OfferStatus.Rejected);
        (offer.UpdatedAt).Should().Be(later);
    }
}
