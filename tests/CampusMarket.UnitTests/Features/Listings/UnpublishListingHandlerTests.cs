using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Features.Listings.UnpublishListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Features.Listings;

public class UnpublishListingHandlerTests
{
    private readonly InMemoryListingRepository _listings = new();

    private UnpublishListingHandler Handler(IUnitOfWork? unitOfWork = null, IListingRepository? listings = null)
        => new(listings ?? _listings, unitOfWork ?? new InMemoryUnitOfWork());

    [Fact]
    public async Task Given_UnpublishListing_When_Handling_Then_TakesActiveListingBackToDraftAndIncrementsVersion()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.InStatus(sellerId, ListingStatus.Active);
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(new UnpublishListingCommand(listing.Id, sellerId));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Id).Should().Be(listing.Id);
        (result.Value.Status).Should().Be(ListingStatus.Draft);
        (result.Value.Version).Should().Be(3);

        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.IsSuccess).Should().BeTrue();
        (stored.Value.Status).Should().Be(ListingStatus.Draft);
        (stored.Value.Version).Should().Be(3);
    }

    [Fact]
    public async Task Given_UnpublishListing_When_Handling_Then_ReturnsNotFoundWhenListingDoesNotExist()
    {
        var result = await Handler().HandleAsync(
            new UnpublishListingCommand(Guid.NewGuid(), Guid.NewGuid()));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task Given_UnpublishListing_When_Handling_Then_ReturnsForbiddenWhenCallerIsNotTheSeller()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(
            new UnpublishListingCommand(listing.Id, Guid.NewGuid()));

        ResultAssert.Failed(result, ErrorType.Forbidden, "Listing.NotOwner");

        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.Value.Status).Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_UnpublishListing_When_Handling_Then_ReturnsNotActiveWhenListingIsReserved()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.InStatus(sellerId, ListingStatus.Reserved);
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(new UnpublishListingCommand(listing.Id, sellerId));

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.NotActive");
    }

    [Fact]
    public async Task Given_UnpublishListing_When_Handling_Then_ReturnsRepositoryErrorWhenUpdateFails()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.InStatus(sellerId, ListingStatus.Active);
        await _listings.AddAsync(listing);
        var failing = new FailingListingRepository(_listings)
        {
            UpdateError = Error.Conflict("Listing.ConcurrencyConflict", "stale")
        };

        var result = await Handler(listings: failing)
            .HandleAsync(new UnpublishListingCommand(listing.Id, sellerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.ConcurrencyConflict");
    }

    [Fact]
    public async Task Given_UnpublishListing_When_Handling_Then_ReturnsSaveErrorWhenUnitOfWorkFails()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.InStatus(sellerId, ListingStatus.Active);
        await _listings.AddAsync(listing);
        var failing = new FailingUnitOfWork(
            Error.Conflict("Persistence.Conflict", "commit failed"));

        var result = await Handler(unitOfWork: failing)
            .HandleAsync(new UnpublishListingCommand(listing.Id, sellerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }

    [Fact]
    public void Given_UnpublishListing_When_MappingResponse_Then_MapsIdStatusAndVersion()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Draft);

        var response = UnpublishListingResponse.FromDomain(listing);

        (response.Id).Should().Be(listing.Id);
        (response.Status).Should().Be(ListingStatus.Draft);
        (response.Version).Should().Be(listing.Version);
    }
}
