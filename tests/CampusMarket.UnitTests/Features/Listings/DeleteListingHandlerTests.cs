using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings.DeleteListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using Xunit;

namespace CampusMarket.UnitTests.Features.Listings;

public class DeleteListingHandlerTests
{
    private readonly InMemoryListingRepository _listings = new();
    private readonly DeleteListingHandler _handler;

    public DeleteListingHandlerTests()
    {
        _handler = new DeleteListingHandler(_listings, new InMemoryUnitOfWork());
    }

    [Theory]
    [InlineData(ListingStatus.Draft)]
    [InlineData(ListingStatus.Active)]
    public async Task HandleAsync_DeletesEditableListing(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id));

        Assert.True(result.IsSuccess);
        var stored = await _listings.GetByIdAsync(listing.Id);
        Assert.False(stored.IsSuccess);
        Assert.Equal("Listing.NotFound", stored.Error!.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenDeletingTwice()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        await _handler.HandleAsync(new DeleteListingCommand(listing.Id));

        var second = await _handler.HandleAsync(new DeleteListingCommand(listing.Id));

        Assert.False(second.IsSuccess);
        Assert.Equal(ErrorType.NotFound, second.Error!.Type);
        Assert.Equal("Listing.NotFound", second.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenListingDoesNotExist()
    {
        var result = await _handler.HandleAsync(new DeleteListingCommand(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal("Listing.NotFound", result.Error.Code);
    }

    [Theory]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public async Task HandleAsync_ReturnsNotEditable_WhenListingIsReservedOrSold(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Listing.NotEditable", result.Error.Code);

        // The listing is still there.
        var stored = await _listings.GetByIdAsync(listing.Id);
        Assert.True(stored.IsSuccess);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenDeleteLosesTheRace()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var failing = new FailingListingRepository(_listings) { DeleteReturnsFalse = true };
        var handler = new DeleteListingHandler(failing, new InMemoryUnitOfWork());

        var result = await handler.HandleAsync(new DeleteListingCommand(listing.Id));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }
}
