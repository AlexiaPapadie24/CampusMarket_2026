using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Features.Listings;
using CampusMarket.Api.Features.Listings.PublishListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Features.Listings;

public class PublishListingHandlerTests
{
    private readonly InMemoryListingRepository _listings = new();

    private PublishListingHandler Handler(IUnitOfWork? unitOfWork = null, IListingRepository? listings = null)
        => new(listings ?? _listings, unitOfWork ?? new InMemoryUnitOfWork());

    [Fact]
    public async Task Given_PublishListing_When_Handling_Then_PublishesDraftAndIncrementsVersion()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.Draft(sellerId);
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(new PublishListingCommand(listing.Id, sellerId));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Id).Should().Be(listing.Id);
        (result.Value.SellerId).Should().Be(sellerId);
        (result.Value.Status).Should().Be(ListingStatus.Active);
        (result.Value.Version).Should().Be(2);

        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.IsSuccess).Should().BeTrue();
        (stored.Value.Status).Should().Be(ListingStatus.Active);
        (stored.Value.Version).Should().Be(2);
    }

    [Fact]
    public async Task Given_PublishListing_When_Handling_Then_ReturnsNotFoundWhenListingDoesNotExist()
    {
        var result = await Handler().HandleAsync(
            new PublishListingCommand(Guid.NewGuid(), Guid.NewGuid()));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task Given_PublishListing_When_Handling_Then_ReturnsForbiddenWhenCallerIsNotTheSeller()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(
            new PublishListingCommand(listing.Id, Guid.NewGuid()));

        ResultAssert.Failed(result, ErrorType.Forbidden, "Listing.NotOwner");

        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.Value.Status).Should().Be(ListingStatus.Draft);
    }

    [Fact]
    public async Task Given_PublishListing_When_Handling_Then_ReturnsNotDraftWhenListingIsAlreadyActive()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.InStatus(sellerId, ListingStatus.Active);
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(new PublishListingCommand(listing.Id, sellerId));

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.NotDraft");
    }

    [Fact]
    public async Task Given_PublishListing_When_Handling_Then_ReturnsRepositoryErrorWhenUpdateFails()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.Draft(sellerId);
        await _listings.AddAsync(listing);
        var failing = new FailingListingRepository(_listings)
        {
            UpdateError = Error.Conflict("Listing.ConcurrencyConflict", "stale")
        };

        var result = await Handler(listings: failing)
            .HandleAsync(new PublishListingCommand(listing.Id, sellerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.ConcurrencyConflict");
    }

    [Fact]
    public async Task Given_PublishListing_When_Handling_Then_ReturnsSaveErrorWhenUnitOfWorkFails()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.Draft(sellerId);
        await _listings.AddAsync(listing);
        var failing = new FailingUnitOfWork(
            Error.Conflict("Persistence.Conflict", "commit failed"));

        var result = await Handler(unitOfWork: failing)
            .HandleAsync(new PublishListingCommand(listing.Id, sellerId));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }

    [Fact]
    public void Given_PublishListing_When_MappingResponse_Then_MapsListingFieldsIncludingSoldPrice()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);

        var response = ListingResponse.FromDomain(listing);

        (response.Id).Should().Be(listing.Id);
        (response.SellerId).Should().Be(listing.SellerId);
        (response.Title).Should().Be(listing.Title);
        (response.Category).Should().Be(listing.Category);
        (response.Condition).Should().Be(listing.Condition);
        (response.AskingPrice).Should().Be(listing.AskingPrice.Amount);
        (response.OriginalPrice).Should().Be(listing.OriginalPrice.Amount);
        (response.AgeInMonths).Should().Be(listing.AgeInMonths);
        (response.Status).Should().Be(ListingStatus.Sold);
        (response.SoldPrice).Should().Be(listing.AskingPrice.Amount);
        (response.Version).Should().Be(listing.Version);
    }
}
