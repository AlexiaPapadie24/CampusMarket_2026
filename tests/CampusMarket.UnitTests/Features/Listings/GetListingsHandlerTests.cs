using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.ValueObjects;
using CampusMarket.Api.Features.Listings.GetListings;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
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
    public async Task Given_GetListings_When_Handling_Then_ReturnsOnlyActiveListings()
    {
        var active = await AddActiveAsync("Active book", Category.Textbooks, 30m);
        await _listings.AddAsync(TestData.InStatus(Guid.NewGuid(), ListingStatus.Draft));
        await _listings.AddAsync(TestData.InStatus(Guid.NewGuid(), ListingStatus.Reserved));
        await _listings.AddAsync(TestData.InStatus(Guid.NewGuid(), ListingStatus.Sold));

        var result = await _handler.HandleAsync(Query());

        var item = (result.Value.Items).Should().ContainSingle().Which;
        (item.Id).Should().Be(active.Id);
        (result.Value.TotalCount).Should().Be(1);
    }

    [Fact]
    public async Task Given_GetListings_When_Handling_Then_FiltersByCategory()
    {
        var book = await AddActiveAsync("Book", Category.Textbooks, 30m);
        await AddActiveAsync("Laptop", Category.Laptops, 1800m);

        var result = await _handler.HandleAsync(Query(category: Category.Textbooks));

        var item = (result.Value.Items).Should().ContainSingle().Which;
        (item.Id).Should().Be(book.Id);
    }

    [Fact]
    public async Task Given_GetListings_When_Handling_Then_FiltersByPriceRangeIncludingTheLimits()
    {
        var cheap = await AddActiveAsync("Cheap", Category.Other, 10m);
        var middle = await AddActiveAsync("Middle", Category.Other, 50m);
        await AddActiveAsync("Expensive", Category.Other, 100m);

        var result = await _handler.HandleAsync(Query(minPrice: 10m, maxPrice: 50m));

        var ids = result.Value.Items.Select(l => l.Id).ToList();
        (ids.Count).Should().Be(2);
        (ids).Should().Contain(cheap.Id);
        (ids).Should().Contain(middle.Id);
    }

    [Fact]
    public async Task Given_GetListings_When_Handling_Then_ReturnsRequestedPageSortedByTitle()
    {
        await AddActiveAsync("C item", Category.Other, 10m);
        await AddActiveAsync("A item", Category.Other, 10m);
        await AddActiveAsync("B item", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(page: 2, pageSize: 1));

        var item = (result.Value.Items).Should().ContainSingle().Which;
        (item.Title).Should().Be("B item");
        (result.Value.Page).Should().Be(2);
        (result.Value.PageSize).Should().Be(1);
        (result.Value.TotalCount).Should().Be(3);
    }

    [Fact]
    public async Task Given_GetListings_When_Handling_Then_ReturnsEmptyPageWhenPageIsBeyondTheEnd()
    {
        await AddActiveAsync("Only one", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(page: 99));

        (result.Value.Items).Should().BeEmpty();
        (result.Value.TotalCount).Should().Be(1);
    }

    [Fact]
    public async Task Given_GetListings_When_Handling_Then_UsesDefaultsWhenPageOrPageSizeIsLessThanOne()
    {
        await AddActiveAsync("Only one", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(page: 0, pageSize: 0));

        (result.Value.Page).Should().Be(1);
        (result.Value.PageSize).Should().Be(20);
        (result.Value.Items).Should().ContainSingle();
    }

    [Fact]
    public async Task Given_GetListings_When_Handling_Then_CapsPageSizeAtTheMaximum()
    {
        await AddActiveAsync("Only one", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(pageSize: 1000));

        (result.Value.PageSize).Should().Be(GetListingsHandler.MaxPageSize);
        (result.Value.Items).Should().ContainSingle();
    }

    [Fact]
    public async Task Given_GetListings_When_MappingResponse_Then_MapsEachListingToASummary()
    {
        var book = await AddActiveAsync("Book", Category.Textbooks, 30m);
        var result = await _handler.HandleAsync(Query());

        var response = result.Value;

        var summary = (response.Items).Should().ContainSingle().Which;
        (summary.Id).Should().Be(book.Id);
        (summary.Title).Should().Be("Book");
        (summary.AskingPrice).Should().Be(30m);
        (summary.Status).Should().Be(ListingStatus.Active);
        (response.TotalCount).Should().Be(1);
    }

    [Fact]
    public async Task Given_SellerId_When_Handling_Then_ReturnsAllListingsOfThatSellerWhateverTheStatus()
    {
        var sellerId = Guid.NewGuid();
        var draft = TestData.InStatus(sellerId, ListingStatus.Draft);
        var reserved = TestData.InStatus(sellerId, ListingStatus.Reserved);
        var sold = TestData.InStatus(sellerId, ListingStatus.Sold);
        await _listings.AddAsync(draft);
        await _listings.AddAsync(reserved);
        await _listings.AddAsync(sold);
        await AddActiveAsync("Someone else's book", Category.Textbooks, 30m);

        var result = await _handler.HandleAsync(
            new GetListingsQuery(null, null, null, 1, 20, sellerId));

        (result.Value.Items.Select(i => i.Id)).Should().BeEquivalentTo(new[] { draft.Id, reserved.Id, sold.Id });
        (result.Value.TotalCount).Should().Be(3);
    }
}
