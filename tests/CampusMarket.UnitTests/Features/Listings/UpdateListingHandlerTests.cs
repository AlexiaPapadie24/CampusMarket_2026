using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings.UpdateListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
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
            listing.SellerId,
            title,
            Category.Laptops,
            Condition.Worn,
            AskingPrice: 150m,
            OriginalPrice: 300m,
            AgeInMonths: 18);

    [Fact]
    public async Task Given_UpdateListing_When_Handling_Then_UpdatesEditableFieldsAndIncrementsVersionWhenDraft()
    {
        var sellerId = Guid.NewGuid();
        var listing = TestData.Draft(sellerId);
        await _listings.AddAsync(listing);
        var initialVersion = listing.Version;

        var result = await _handler.HandleAsync(CommandFor(listing));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Title).Should().Be("Updated title");
        (result.Value.Category).Should().Be(Category.Laptops);
        (result.Value.Condition).Should().Be(Condition.Worn);
        (result.Value.AskingPrice).Should().Be(150m);
        (result.Value.OriginalPrice).Should().Be(300m);
        (result.Value.AgeInMonths).Should().Be(18);
        (result.Value.Version).Should().Be(initialVersion + 1);

        // SellerId, Status and SoldPrice can never change through this slice.
        (result.Value.SellerId).Should().Be(sellerId);
        (result.Value.Status).Should().Be(ListingStatus.Draft);
        (result.Value.SoldPrice).Should().BeNull();

        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.IsSuccess).Should().BeTrue();
        (stored.Value.Title).Should().Be("Updated title");
        (stored.Value.Version).Should().Be(initialVersion + 1);
    }

    [Fact]
    public async Task Given_UpdateListing_When_CallerIsNotTheOwner_Then_ReturnsForbidden()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);

        var command = CommandFor(listing) with { SellerId = Guid.NewGuid() };
        var result = await _handler.HandleAsync(command);

        ResultAssert.Failed(result, ErrorType.Forbidden, "Listing.NotOwner");
        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.Value.Title).Should().Be(listing.Title);
    }

    [Fact]
    public async Task Given_UpdateListing_When_Handling_Then_UpdatesActiveListing()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(CommandFor(listing, "Active updated"));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Title).Should().Be("Active updated");
        (result.Value.Status).Should().Be(ListingStatus.Active);
    }

    [Fact]
    public async Task Given_UpdateListing_When_Handling_Then_ReturnsNotFoundWhenListingDoesNotExist()
    {
        var command = new UpdateListingCommand(
            Guid.NewGuid(), Guid.NewGuid(), "Title", Category.Other, Condition.Good, 10m, 20m, 1);

        var result = await _handler.HandleAsync(command);

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.NotFound);
        (result.Error.Code).Should().Be("Listing.NotFound");
    }

    [Fact]
    public async Task Given_UpdateListing_When_Handling_Then_ReturnsValidationErrorWhenBodyIsInvalid()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var command = new UpdateListingCommand(
            listing.Id, listing.SellerId, "", Category.Textbooks, Condition.Good, -1m, 0m, -5);

        var result = await _handler.HandleAsync(command);

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.Validation);
        (result.Error.Code).Should().Be("Validation.Invalid");

        // The listing is left untouched.
        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.Value.Version).Should().Be(listing.Version);
    }

    [Theory]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public async Task Given_UpdateListing_When_Handling_Then_ReturnsNotEditableWhenListingIsReservedOrSold(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(CommandFor(listing));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.Conflict);
        (result.Error.Code).Should().Be("Listing.NotEditable");
    }

    [Fact]
    public async Task Given_UpdateListing_When_Handling_Then_ReturnsMoneyErrorWhenAskingPriceExceedsTheLimit()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var command = new UpdateListingCommand(
            listing.Id, listing.SellerId, "Title", Category.Other, Condition.Good,
            AskingPrice: 1_000_001m, OriginalPrice: 10m, AgeInMonths: 1);

        var result = await _handler.HandleAsync(command);

        ResultAssert.Failed(result, ErrorType.Validation, "Money.TooLarge");
    }

    [Fact]
    public async Task Given_UpdateListing_When_Handling_Then_ReturnsMoneyErrorWhenOriginalPriceExceedsTheLimit()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var command = new UpdateListingCommand(
            listing.Id, listing.SellerId, "Title", Category.Other, Condition.Good,
            AskingPrice: 10m, OriginalPrice: 1_000_001m, AgeInMonths: 1);

        var result = await _handler.HandleAsync(command);

        ResultAssert.Failed(result, ErrorType.Validation, "Money.TooLarge");
    }

    [Fact]
    public async Task Given_UpdateListing_When_Handling_Then_ReturnsRepositoryErrorWhenUpdateFails()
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
    public async Task Given_UpdateListing_When_Handling_Then_ReturnsSaveErrorWhenUnitOfWorkFails()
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
    public void Given_UpdateListing_When_MappingResponse_Then_MapsListingFields()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);

        var response = UpdateListingResponse.FromDomain(listing);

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
