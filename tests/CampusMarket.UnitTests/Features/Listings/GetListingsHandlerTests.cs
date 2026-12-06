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
        int pageSize = 20,
        string? search = null,
        string? sort = null)
        => new(category, minPrice, maxPrice, page, pageSize, Search: search, Sort: sort);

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

    // ---------- Search and sort ----------

    private async Task<Listing> AddActiveWithOriginalPriceAsync(string title, decimal askingPrice, decimal originalPrice)
    {
        var listing = Listing.CreateDraft(
            Guid.NewGuid(),
            title,
            Category.Other,
            Condition.Good,
            Money.Create(askingPrice).Value,
            Money.Create(originalPrice).Value,
            ageInMonths: 6).Value;
        listing.Publish();
        await _listings.AddAsync(listing);
        return listing;
    }

    [Fact]
    public async Task Given_Search_When_Handling_Then_ReturnsOnlyTitlesThatContainItIgnoringCase()
    {
        var algebra = await AddActiveAsync("Linear Algebra", Category.Textbooks, 70m);
        await AddActiveAsync("ThinkPad T480", Category.Laptops, 1300m);

        var result = await _handler.HandleAsync(Query(search: "  ALGEBRA "));

        var item = (result.Value.Items).Should().ContainSingle().Which;
        (item.Id).Should().Be(algebra.Id);
        (result.Value.TotalCount).Should().Be(1);
    }

    [Fact]
    public async Task Given_EmptySearch_When_Handling_Then_ReturnsEveryActiveListing()
    {
        await AddActiveAsync("Linear Algebra", Category.Textbooks, 70m);
        await AddActiveAsync("ThinkPad T480", Category.Laptops, 1300m);

        var result = await _handler.HandleAsync(Query(search: "   "));

        (result.Value.TotalCount).Should().Be(2);
    }

    [Fact]
    public async Task Given_SortByPrice_When_Handling_Then_ReturnsCheapestFirst()
    {
        await AddActiveAsync("B middle", Category.Other, 50m);
        await AddActiveAsync("A expensive", Category.Other, 90m);
        await AddActiveAsync("C cheap", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(sort: "price"));

        (result.Value.Items.Select(l => l.AskingPrice)).Should().Equal(10m, 50m, 90m);
    }

    [Fact]
    public async Task Given_SortByPriceDescending_When_Handling_Then_ReturnsMostExpensiveFirst()
    {
        await AddActiveAsync("B middle", Category.Other, 50m);
        await AddActiveAsync("A expensive", Category.Other, 90m);
        await AddActiveAsync("C cheap", Category.Other, 10m);

        var result = await _handler.HandleAsync(Query(sort: "price-desc"));

        (result.Value.Items.Select(l => l.AskingPrice)).Should().Equal(90m, 50m, 10m);
    }

    [Fact]
    public async Task Given_SortByDiscount_When_Handling_Then_ReturnsBiggestDiscountFirst()
    {
        var small = await AddActiveWithOriginalPriceAsync("Small discount", 90m, 100m);   // -10%
        var big = await AddActiveWithOriginalPriceAsync("Big discount", 20m, 100m);       // -80%
        var middle = await AddActiveWithOriginalPriceAsync("Middle discount", 50m, 100m); // -50%

        var result = await _handler.HandleAsync(Query(sort: "discount"));

        (result.Value.Items.Select(l => l.Id)).Should().Equal(big.Id, middle.Id, small.Id);
    }

    [Fact]
    public async Task Given_UnknownSort_When_Handling_Then_FallsBackToTitleOrder()
    {
        await AddActiveAsync("Zebra notes", Category.Other, 10m);
        await AddActiveAsync("apple notes", Category.Other, 90m);

        var result = await _handler.HandleAsync(Query(sort: "whatever"));

        (result.Value.Items.Select(l => l.Title)).Should().Equal("apple notes", "Zebra notes");
    }

    [Fact]
    public async Task Given_SearchAndSort_When_Handling_Then_PagesTheSortedMatches()
    {
        await AddActiveAsync("Calculus I", Category.Textbooks, 40m);
        await AddActiveAsync("Calculus II", Category.Textbooks, 20m);
        await AddActiveAsync("Physics", Category.Textbooks, 5m);

        var result = await _handler.HandleAsync(Query(search: "calculus", sort: "price", page: 2, pageSize: 1));

        var item = (result.Value.Items).Should().ContainSingle().Which;
        (item.Title).Should().Be("Calculus I");
        (result.Value.TotalCount).Should().Be(2);
    }
}
