using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings;
using CampusMarket.Api.Features.Listings.GetListingById;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
using Xunit;
namespace CampusMarket.UnitTests.Features.Listings;

public class GetListingByIdHandlerTests
{
    private readonly InMemoryListingRepository _listings = new();
    private readonly GetListingByIdHandler _handler;

    public GetListingByIdHandlerTests()
    {
        _handler = new GetListingByIdHandler(_listings);
    }

    [Fact]
    public async Task Given_GetListingById_When_Handling_Then_ReturnsListingWhenItExists()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Id).Should().Be(listing.Id);
    }

    [Fact]
    public async Task Given_GetListingById_When_Handling_Then_ReturnsNotFoundWhenListingDoesNotExist()
    {
        var result = await _handler.HandleAsync(new GetListingByIdQuery(Guid.NewGuid()));

        (result.IsSuccess).Should().BeFalse();
        (result.Error!.Type).Should().Be(ErrorType.NotFound);
        (result.Error.Code).Should().Be("Listing.NotFound");
    }

    [Fact]
    public async Task Given_GetListingById_When_Handling_Then_ReturnsDraftListingBecauseLookupByIdIgnoresStatus()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Draft);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.Status).Should().Be(ListingStatus.Draft);
    }

    [Fact]
    public void Given_GetListingById_When_MappingResponse_Then_HasNoSoldPriceWhenListingIsNotSold()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);

        var response = ListingResponse.FromDomain(listing);

        (response.Status).Should().Be(ListingStatus.Active);
        (response.SoldPrice).Should().BeNull();
    }

    [Fact]
    public void Given_GetListingById_When_MappingResponse_Then_HasSoldPriceWhenListingIsSold()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);

        var response = ListingResponse.FromDomain(listing);

        (response.Status).Should().Be(ListingStatus.Sold);
        (response.SoldPrice).Should().Be(listing.AskingPrice.Amount);
    }
}
