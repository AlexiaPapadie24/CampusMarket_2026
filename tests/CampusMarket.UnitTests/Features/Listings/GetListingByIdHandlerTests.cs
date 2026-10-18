using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Features.Listings.GetListingById;
using CampusMarket.Api.Infrastructure;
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
    public async Task HandleAsync_ReturnsListing_WhenItExists()
    {
        var listing = TestData.Draft(Guid.NewGuid());
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal(listing.Id, result.Value.Id);
    }

    [Fact]
    public async Task HandleAsync_ReturnsNotFound_WhenListingDoesNotExist()
    {
        var result = await _handler.HandleAsync(new GetListingByIdQuery(Guid.NewGuid()));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error!.Type);
        Assert.Equal("Listing.NotFound", result.Error.Code);
    }

    [Fact]
    public async Task HandleAsync_ReturnsDraftListing_BecauseLookupByIdIgnoresStatus()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Draft);
        await _listings.AddAsync(listing);

        var result = await _handler.HandleAsync(new GetListingByIdQuery(listing.Id));

        Assert.True(result.IsSuccess);
        Assert.Equal(ListingStatus.Draft, result.Value.Status);
    }

    [Fact]
    public void Response_HasNoSoldPrice_WhenListingIsNotSold()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Active);

        var response = GetListingByIdResponse.FromDomain(listing);

        Assert.Equal(ListingStatus.Active, response.Status);
        Assert.Null(response.SoldPrice);
    }

    [Fact]
    public void Response_HasSoldPrice_WhenListingIsSold()
    {
        var listing = TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold);

        var response = GetListingByIdResponse.FromDomain(listing);

        Assert.Equal(ListingStatus.Sold, response.Status);
        Assert.Equal(listing.AskingPrice.Amount, response.SoldPrice);
    }
}
