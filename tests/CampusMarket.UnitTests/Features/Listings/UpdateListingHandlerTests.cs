using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings.UpdateListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using Xunit;

namespace CampusMarket.UnitTests.Features.Listings;

public class UpdateListingHandlerTests
{
    private readonly InMemoryListingRepository _listings = new();
    private readonly UpdateListingHandler _handler;

    public UpdateListingHandlerTests()
    {
        _handler = new UpdateListingHandler(_listings, new InMemoryUnitOfWork());
    }

    private static UpdateListingCommand CommandFor(Listing listing, string title = "Updated title")
        => new(
            listing.Id,
            title,
            Category.Laptops,
            Condition.Worn,
            AskingPrice: 150m,
            OriginalPrice: 300m,
            AgeInMonths: 18);

    [Fact]
    public async Task HandleAsync_UpdatesEditableFieldsAndIncrementsVersion_WhenDraft()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.Draft(sellerId);
        await _listings.AddAsync(listing);
        var initialVersion = listing.Version;

        var result = await _handler.HandleAsync(CommandFor(listing));

        Assert.True(result.IsSuccess);
        Assert.Equal("Updated title", result.Value.Title);
        Assert.Equal(Category.Laptops, result.Value.Category);
        Assert.Equal(Condition.Worn, result.Value.Condition);
        Assert.Equal(150m, result.Value.AskingPrice);
        Assert.Equal(300m, result.Value.OriginalPrice);
        Assert.Equal(18, result.Value.AgeInMonths);
        Assert.Equal(initialVersion + 1, result.Value.Version);

        // SellerId, Status and SoldPrice can never change through this slice.
        Assert.Equal(sellerId, result.Value.SellerId);
        Assert.Equal(ListingStatus.Draft, result.Value.Status);
        Assert.Null(result.Value.SoldPrice);

        var stored = await _listings.GetByIdAsync(listing.Id);
        Assert.True(stored.IsSuccess);
        Assert.Equal("Updated title", stored.Value.Title);
        Assert.Equal(initialVersion + 1, stored.Value.Version);
    }

    [Fact]
    public async Task HandleAsync_UpdatesActiveListing()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(CommandFor(listing, "Active updated"));

        Assert.True(result.IsSuccess);
        Assert.Equal("Active updated", result.Value.Title);
        Assert.Equal(ListingStatus.Active, result.Value.Status);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenListingDoesNotExist()
    {
        var command = new UpdateListingCommand(
            Guid.NewGuid(), "Title", Category.Other, Condition.Good, 10m, 20m, 1);

        var result = await _handler.HandleAsync(command);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal("Listing.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsValidationError_WhenBodyIsInvalid()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var command = new UpdateListingCommand(
            listing.Id, "", Category.Textbooks, Condition.Good, -1m, 0m, -5);

        var result = await _handler.HandleAsync(command);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error!.Type);
        Assert.Equal("Validation.Invalid", result.Error.Code);

        // The listing is left untouched.
        var stored = await _listings.GetByIdAsync(listing.Id);
        Assert.Equal(listing.Version, stored.Value.Version);
    }

    [Theory]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public async Task HandleAsync_ReturnsNotEditable_WhenListingIsReservedOrSold(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(CommandFor(listing));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.Error!.Type);
        Assert.Equal("Listing.NotEditable", result.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsMoneyError_WhenAskingPriceExceedsTheLimit()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var command = new UpdateListingCommand(
            listing.Id, "Title", Category.Other, Condition.Good,
            AskingPrice: 1_000_001m, OriginalPrice: 10m, AgeInMonths: 1);

        var result = await _handler.HandleAsync(command);

        ResultAssert.Failed(result, ErrorType.Validation, "Money.TooLarge");
    }

    [Fact]
    public async Task HandleAsync_ReturnsMoneyError_WhenOriginalPriceExceedsTheLimit()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var command = new UpdateListingCommand(
            listing.Id, "Title", Category.Other, Condition.Good,
            AskingPrice: 10m, OriginalPrice: 1_000_001m, AgeInMonths: 1);

        var result = await _handler.HandleAsync(command);

        ResultAssert.Failed(result, ErrorType.Validation, "Money.TooLarge");
    }

    [Fact]
    public async Task HandleAsync_ReturnsRepositoryError_WhenUpdateFails()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var failing = new FailingListingRepository(_listings)
        {
            UpdateError = Error.Conflict("Listing.ConcurrencyConflict", "stale")
        };
        var handler = new UpdateListingHandler(failing, new InMemoryUnitOfWork());

        var result = await handler.HandleAsync(CommandFor(listing));

        ResultAssert.Failed(result, ErrorType.Conflict, "Listing.ConcurrencyConflict");
    }

    [Fact]
    public async Task HandleAsync_ReturnsSaveError_WhenUnitOfWorkFails()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var handler = new UpdateListingHandler(
            _listings,
            new FailingUnitOfWork(Error.Conflict("Persistence.Conflict", "commit failed")));

        var result = await handler.HandleAsync(CommandFor(listing));

        ResultAssert.Failed(result, ErrorType.Conflict, "Persistence.Conflict");
    }

    [Fact]
    public void Response_MapsListingFields()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);

        var response = UpdateListingResponse.FromDomain(listing);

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
