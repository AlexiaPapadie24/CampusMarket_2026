using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Offers.MakeOffer;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Offers;

public class MakeOfferHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid SellerId = Guid.NewGuid();
    private static readonly Guid BuyerId = Guid.NewGuid();

    private readonly InMemoryListingRepository _listings = new();
    private readonly InMemoryOfferRepository _offers = new();

    private MakeOfferHandler Handler(IUnitOfWork? unitOfWork = null)
        => new(_listings, _offers, unitOfWork ?? new InMemoryUnitOfWork(), new FixedTimeProvider(Now));

    private async Task<Listing> AddActiveListingAsync()
    {
        var listing = TestData.InStatus(SellerId, ListingStatus.Active);
        await _listings.AddAsync(listing);
        return listing;
    }

    [Fact]
    public async Task Given_ActiveListing_When_MakingAnOffer_Then_StoresAPendingOffer()
    {
        var listing = await AddActiveListingAsync();

        var result = await Handler().HandleAsync(new MakeOfferCommand(listing.Id, BuyerId, 70m));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Status).Should().Be(OfferStatus.Pending);
        (result.Value.Amount).Should().Be(70m);
        (result.Value.WaitingFor).Should().Be(SellerId);
        var stored = await _offers.GetByIdAsync(result.Value.Id);
        (stored.IsSuccess).Should().BeTrue();
    }

    [Fact]
    public async Task Given_UnknownListing_When_MakingAnOffer_Then_ReturnsNotFound()
    {
        var result = await Handler().HandleAsync(new MakeOfferCommand(Guid.NewGuid(), BuyerId, 70m));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task Given_AnOpenOfferAlready_When_MakingAnotherOne_Then_ReturnsAlreadyOpen()
    {
        var listing = await AddActiveListingAsync();
        await Handler().HandleAsync(new MakeOfferCommand(listing.Id, BuyerId, 70m));

        var result = await Handler().HandleAsync(new MakeOfferCommand(listing.Id, BuyerId, 75m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Offer.AlreadyOpen");
    }

    [Fact]
    public async Task Given_InvalidAmount_When_MakingAnOffer_Then_ReturnsTheDomainError()
    {
        var listing = await AddActiveListingAsync();

        var result = await Handler().HandleAsync(new MakeOfferCommand(listing.Id, BuyerId, 150m));

        ResultAssert.Failed(result, ErrorType.Validation, "Offer.NotBelowAskingPrice");
    }

    [Fact]
    public async Task Given_SaveFails_When_MakingAnOffer_Then_ReturnsTheSaveError()
    {
        var listing = await AddActiveListingAsync();
        var error = Error.Conflict("Db.Failed", "Save failed.");

        var result = await Handler(new FailingUnitOfWork(error)).HandleAsync(new MakeOfferCommand(listing.Id, BuyerId, 70m));

        ResultAssert.Failed(result, ErrorType.Conflict, "Db.Failed");
    }
}
