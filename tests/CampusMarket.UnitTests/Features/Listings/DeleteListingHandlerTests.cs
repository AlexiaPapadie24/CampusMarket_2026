using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings.DeleteListing;
using CampusMarket.Api.Infrastructure;
using CampusMarket.UnitTests.Fakes;
using FluentAssertions;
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
    public async Task Given_DeleteListing_When_Handling_Then_DeletesEditableListing(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, listing.SellerId));

        (result.IsSuccess).Should().BeTrue();
        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.IsSuccess).Should().BeFalse();
        (stored.Error!.Code).Should().Be("Listing.NotFound");
    }

    [Fact]
    public async Task Given_DeleteListing_When_CallerIsNotTheOwner_Then_ReturnsForbidden()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, Guid.NewGuid()));

        ResultAssert.Failed(result, ErrorType.Forbidden, "Listing.NotOwner");
        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.IsSuccess).Should().BeTrue();
    }

    [Fact]
    public async Task Given_DeleteListing_When_Handling_Then_ReturnsNotFoundWhenDeletingTwice()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        await _handler.HandleAsync(new DeleteListingCommand(listing.Id, listing.SellerId));

        var second = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, listing.SellerId));

        (second.IsSuccess).Should().BeFalse();
        (second.Error!.Type).Should().Be(ErrorType.NotFound);
        (second.Error.Code).Should().Be("Listing.NotFound");
    }

    [Fact]
    public async Task Given_DeleteListing_When_Handling_Then_ReturnsNotFoundWhenListingDoesNotExist()
    {
        var result = await _handler.HandleAsync(new DeleteListingCommand(Guid.NewGuid(), Guid.NewGuid()));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.NotFound);
        (result.Error.Code).Should().Be("Listing.NotFound");
    }

    [Theory]
    [InlineData(ListingStatus.Reserved)]
    [InlineData(ListingStatus.Sold)]
    public async Task Given_DeleteListing_When_Handling_Then_ReturnsNotEditableWhenListingIsReservedOrSold(ListingStatus status)
    {
        var listing = TestData.InStatus(Guid.NewGuid(), status);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(new DeleteListingCommand(listing.Id, listing.SellerId));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.Conflict);
        (result.Error.Code).Should().Be("Listing.NotEditable");

        // The listing is still there.
        var stored = await _listings.GetByIdAsync(listing.Id);
        (stored.IsSuccess).Should().BeTrue();
    }

    [Fact]
    public async Task Given_DeleteListing_When_Handling_Then_ReturnsNotFoundWhenDeleteLosesTheRace()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);
        var failing = new FailingListingRepository(_listings) { DeleteReturnsFalse = true };
        var handler = new DeleteListingHandler(failing, new InMemoryUnitOfWork());

        var result = await handler.HandleAsync(new DeleteListingCommand(listing.Id, listing.SellerId));

        ResultAssert.Failed(result, ErrorType.NotFound, "Listing.NotFound");
    }
}
