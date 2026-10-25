using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Features.Listings.PublishListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using Xunit;

namespace CampusMarket.UnitTests.Features.Listings;

public class PublishListingHandlerTests
{
    private readonly InMemoryListingRepository _listings = new();

    private PublishListingHandler Handler(IUnitOfWork? unitOfWork = null, IListingRepository? listings = null)
        => new(listings ?? _listings, unitOfWork ?? new InMemoryUnitOfWork());

    [Fact]
    public async Task HandleAsync_PublishesDraftAndIncrementsVersion()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.Draft(sellerId);
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(new PublishListingCommand(listing.Id, sellerId));

        Assert.True(result.IsSuccess);
        Assert.Equal(listing.Id, result.Value.Id);
        Assert.Equal(sellerId, result.Value.SellerId);
        Assert.Equal(ListingStatus.Active, result.Value.Status);
        Assert.Equal(2, result.Value.Version);

        var stored = await _listings.GetByIdAsync(listing.Id);
        Assert.True(stored.IsSuccess);
        Assert.Equal(ListingStatus.Active, stored.Value.Status);
        Assert.Equal(2, stored.Value.Version);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenListingDoesNotExist()
    {
        var result = await Handler().HandleAsync(
            new PublishListingCommand(Guid.NewGuid(), Guid.NewGuid()));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }

    [Fact]
    public async Task HandleAsync_ReturnsForbidden_WhenCallerIsNotTheSeller()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(
            new PublishListingCommand(listing.Id, Guid.NewGuid()));

        ResultAssert.Failed(result, ErrorType.Forbidden, "Listing.NotOwner");

        var stored = await _listings.GetByIdAsync(listing.Id);
        Assert.Equal(ListingStatus.Draft, stored.Value.Status);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotDraft_WhenListingIsAlreadyActive()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.InStatus(sellerId, ListingStatus.Active);
        await _listings.AddAsync(listing);

        var result = await Handler().HandleAsync(new PublishListingCommand(listing.Id, sellerId));

        ResultAssert.Failed(result, ErrorType.Validation, "Listing.NotDraft");
    }

    [Fact]
    public async Task HandleAsync_ReturnsRepositoryError_WhenUpdateFails()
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
    public async Task HandleAsync_ReturnsSaveError_WhenUnitOfWorkFails()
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
    public void Response_MapsListingFieldsIncludingSoldPrice()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);

        var response = PublishListingResponse.FromDomain(listing);

        Assert.Equal(listing.Id, response.Id);
        Assert.Equal(listing.SellerId, response.SellerId);
        Assert.Equal(listing.Title, response.Title);
        Assert.Equal(listing.Category, response.Category);
        Assert.Equal(listing.Condition, response.Condition);
        Assert.Equal(listing.AskingPrice.Amount, response.AskingPrice);
        Assert.Equal(listing.OriginalPrice.Amount, response.OriginalPrice);
        Assert.Equal(listing.AgeInMonths, response.AgeInMonths);
        Assert.Equal(ListingStatus.Sold, response.Status);
        Assert.Equal(listing.AskingPrice.Amount, response.SoldPrice);
        Assert.Equal(listing.Version, response.Version);
    }
}
