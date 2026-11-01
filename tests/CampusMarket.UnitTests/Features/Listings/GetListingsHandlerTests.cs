using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.ValueObjects;
using CampusMarket.Api.Features.Listings.GetListings;
using CampusMarket.Api.Infrastructure;
using Xunit;

namespace CampusMarket.UnitTests.Features.Listings;

public class GetListingsHandlerTests
{
    private readonly InMemoryListingRepository _listings = new();
    private readonly GetListingsHandler _handler;

    public GetListingsHandlerTests()
    {
        _handler = new GetListingsHandler(_listings);
    }

    private async Task<Listing> AddActiveAsync(string title, Category category, decimal askingPrice)
    {
        var listing = Listing.CreateDraft(
            Guid.NewGuid(),
            title,
            category,
            Condition.Good,
            Money.Create(askingPrice).Value,
            Money.Create(askingPrice * 2).Value,
            ageInMonths: 6).Value;
        listing.Publish();
        await _listings.AddAsync(listing);
        return listing;
    }

    private static GetListingsQuery Query(
        Category? category = null,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        int page = 1,
        int pageSize = 20)
        => new(category, minPrice, maxPrice, page, pageSize);

    [Fact]
    public async Task HandleAsync_ReturnsOnlyActiveListings()
    {
        var active = await AddActiveAsync("Active book", Category.Textbooks, 30m);
        await _listings.AddAsync(TestData.InStatus(Guid.NewGuid(), ListingStatus.Draft));
        await _listings.AddAsync(TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved));
        await _listings.AddAsync(TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold));

        var result = await _handler.HandleAsync(Query());

        var item = Assert.Single(result.Value.Items);
        Assert.Equal(active.Id, item.Id);
        Assert.Equal(1, result.Value.TotalCount);
    }

    [Fact]
    public async Task HandleAsync_FiltersByCategory()
    {
        var book = await AddActiveAsync("Book", Category.Textbooks, 30m);
        await AddActiveAsync("Laptop", Category.Laptops, 1800m);

        var result = await _handler.HandleAsync(Query(category: Category.Textbooks));

        var item = Assert.Single(result.Value.Items);
        Assert.Equal(book.Id, item.Id);
    }

    [Fact]
    public async Task HandleAsync_FiltersByPriceRange_IncludingTheLimits()
    {
        var cheap = await AddActiveAsync("Cheap", Category.Other, 10m);
        var middle = await AddActiveAsync("Middle", Category.Other, 50m);
        await AddActiveAsync("Expensive", Category.Other, 100m);

        var result = await _handler.HandleAsync(Query(minPrice: 10m, maxPrice: 50m));

        var ids = result.Value.Items.Select(l => l.Id).ToList();
        Assert.Equal(2, ids.Count);
        Assert.Contains(cheap.Id, ids);
        Assert.Contains(middle.Id, ids);
    }

    [Fact]
    public async Task HandleAsync_ReturnsRequestedPage_SortedByTitle()
    {
        await AddActiveAsync("C item", Category.Other, 10m);
        await AddActiveAsync("A item", Category.Other, 10m);
        await AddActiveAsync("B item", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(page: 2, pageSize: 1));

        var item = Assert.Single(result.Value.Items);
        Assert.Equal("B item", item.Title);
        Assert.Equal(2, result.Value.Page);
        Assert.Equal(1, result.Value.PageSize);
        Assert.Equal(3, result.Value.TotalCount);
    }

    [Fact]
    public async Task HandleAsync_ReturnsEmptyPage_WhenPageIsBeyondTheEnd()
    {
        await AddActiveAsync("Only one", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(page: 99));

        Assert.Empty(result.Value.Items);
        Assert.Equal(1, result.Value.TotalCount);
    }

    [Fact]
    public async Task HandleAsync_UsesDefaults_WhenPageOrPageSizeIsLessThanOne()
    {
        await AddActiveAsync("Only one", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(page: 0, pageSize: 0));

        Assert.Equal(1, result.Value.Page);
        Assert.Equal(20, result.Value.PageSize);
        Assert.Single(result.Value.Items);
    }

    [Fact]
    public async Task HandleAsync_CapsPageSizeAtTheMaximum()
    {
        await AddActiveAsync("Only one", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(pageSize: 1000));

        Assert.Equal(GetListingsHandler.MaxPageSize, result.Value.PageSize);
        Assert.Single(result.Value.Items);
    }

    [Fact]
    public async Task Response_MapsEachListingToASummary()
    {
        var book = await AddActiveAsync("Book", Category.Textbooks, 30m);
        var result = await _handler.HandleAsync(Query());

        var response = result.Value;

        var summary = Assert.Single(response.Items);
        Assert.Equal(book.Id, summary.Id);
        Assert.Equal("Book", summary.Title);
        Assert.Equal(30m, summary.AskingPrice);
        Assert.Equal(ListingStatus.Active, summary.Status);
        Assert.Equal(1, response.TotalCount);
    }
}
