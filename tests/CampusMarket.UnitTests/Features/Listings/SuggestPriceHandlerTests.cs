using CampusMarket.Api.Common;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.ValueObjects;
using CampusMarket.Api.Features.Listings.SuggestPrice;
using CampusMarket.Api.Infrastructure;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Listings;

public class SuggestPriceHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly InMemoryListingRepository _listings = new();

    private SuggestPriceHandler Handler(PriceSuggestion? suggestion = null)
        => new(_listings, new StubPriceSuggester(suggestion));

    private sealed class StubPriceSuggester(PriceSuggestion? suggestion) : IPriceSuggester
    {
        public PriceSuggestion? Suggest(Category category, Condition condition, int ageInMonths, decimal listPrice)
            => suggestion;
    }

    private static SuggestPriceQuery Query(
        Category category = Category.Laptops,
        Condition condition = Condition.Good,
        int ageInMonths = 24,
        decimal originalPrice = 3500m)
        => new(category, condition, ageInMonths, originalPrice);

    private static Listing ListingWithPrice(
        decimal price,
        Category category = Category.Laptops,
        Condition condition = Condition.Good,
        decimal? originalPrice = null,
        int ageInMonths = 12)
        => Listing.CreateDraft(
            Guid.NewGuid(),
            "Comparable listing",
            category,
            condition,
            Money.Create(price).Value,
            Money.Create(originalPrice ?? price * 2).Value,
            ageInMonths).Value;

    private static Listing SoldListing(
        decimal soldPrice,
        Category category = Category.Laptops,
        Condition condition = Condition.Good,
        decimal? originalPrice = null,
        int ageInMonths = 12)
    {
        var listing = ListingWithPrice(soldPrice, category, condition, originalPrice, ageInMonths);
        listing.Publish();
        var reservation = listing.Reserve(Guid.NewGuid(), Now).Value;
        listing.MarkSold(reservation, Money.Create(soldPrice).Value);
        return listing;
    }

    [Fact]
    public async Task Given_ModelIsAvailable_When_SuggestingPrice_Then_UsesModelSuggestion()
    {
        var result = await Handler(new PriceSuggestion(123.45m, 12m)).HandleAsync(Query());

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(123.45m);
        (result.Value.Rmse).Should().Be(12m);
        (result.Value.Min).Should().Be(111.45m);
        (result.Value.Max).Should().Be(135.45m);
        (result.Value.Mode).Should().Be("model");
        (result.Value.SampleSize).Should().Be(0);
    }

    [Fact]
    public async Task Given_ModelSuggestionAboveTheLimit_When_SuggestingPrice_Then_CapsTheSuggestion()
    {
        var result = await Handler(new PriceSuggestion(1_500_000m, 100m)).HandleAsync(Query());

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(1_000_000m);
        (result.Value.Rmse).Should().Be(100m);
        (result.Value.Min).Should().Be(999_900m);
        (result.Value.Max).Should().Be(1_000_000m);
    }

    [Fact]
    public async Task Given_ModelAndRealSoldListings_When_SuggestingPrice_Then_ModelStaysPrimary()
    {
        await _listings.AddAsync(SoldListing(100m, originalPrice: 3500m, ageInMonths: 24));
        await _listings.AddAsync(SoldListing(200m, originalPrice: 3500m, ageInMonths: 24));

        var result = await Handler(new PriceSuggestion(1000m, 100m)).HandleAsync(Query());

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(1000m);
        (result.Value.Rmse).Should().Be(100m);
        (result.Value.Min).Should().Be(900m);
        (result.Value.Max).Should().Be(1100m);
        (result.Value.Mode).Should().Be("model");
        (result.Value.SampleSize).Should().Be(0);
    }

    [Fact]
    public async Task Given_SuggestPrice_When_NoComparableListingsExist_Then_UsesConditionAndAgeBaseline()
    {
        var result = await Handler().HandleAsync(Query());

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(1463.00m);
        (result.Value.Rmse).Should().Be(219.45m);
        (result.Value.Min).Should().Be(1243.55m);
        (result.Value.Max).Should().Be(1682.45m);
        (result.Value.Mode).Should().Be("baseline");
        (result.Value.SampleSize).Should().Be(0);
    }

    [Theory]
    [InlineData(Condition.New, 0, 1000, 750.00)]
    [InlineData(Condition.Worn, 50, 1000, 175.00)]
    public async Task Given_SuggestPrice_When_NoComparableListingsExist_Then_AppliesTheConditionFactor(
        Condition condition,
        int ageInMonths,
        decimal originalPrice,
        decimal expectedPrice)
    {
        var result = await Handler().HandleAsync(
            Query(condition: condition, ageInMonths: ageInMonths, originalPrice: originalPrice));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(expectedPrice);
    }

    [Fact]
    public async Task Given_SuggestPrice_When_SoldListingsExist_Then_UsesTheirAverageAndRmse()
    {
        await _listings.AddAsync(SoldListing(100m, originalPrice: 3500m, ageInMonths: 24));
        await _listings.AddAsync(SoldListing(200m, originalPrice: 3500m, ageInMonths: 24));

        var result = await Handler().HandleAsync(Query());

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(150m);
        (result.Value.Rmse).Should().Be(50m);
        (result.Value.Min).Should().Be(100m);
        (result.Value.Max).Should().Be(200m);
        (result.Value.SampleSize).Should().Be(2);
    }

    [Theory]
    [InlineData(Condition.New, 172.50, 57.50, 115.00, 230.00)]
    [InlineData(Condition.Good, 150.00, 50.00, 100.00, 200.00)]
    [InlineData(Condition.Worn, 105.00, 35.00, 70.00, 140.00)]
    public async Task Given_SoldListingsExist_When_ConditionChanges_Then_AdjustsTheMarketAverage(
        Condition condition,
        decimal expectedPrice,
        decimal expectedRmse,
        decimal expectedMin,
        decimal expectedMax)
    {
        await _listings.AddAsync(SoldListing(100m, originalPrice: 3500m, ageInMonths: 24));
        await _listings.AddAsync(SoldListing(200m, originalPrice: 3500m, ageInMonths: 24));

        var result = await Handler().HandleAsync(Query(condition: condition));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(expectedPrice);
        (result.Value.Rmse).Should().Be(expectedRmse);
        (result.Value.Min).Should().Be(expectedMin);
        (result.Value.Max).Should().Be(expectedMax);
        (result.Value.SampleSize).Should().Be(2);
    }

    [Theory]
    [InlineData(Condition.New, 230.00)]
    [InlineData(Condition.Good, 200.00)]
    [InlineData(Condition.Worn, 140.00)]
    public async Task Given_OnlyActiveListingsExist_When_ConditionChanges_Then_AdjustsTheAskingAverage(
        Condition condition,
        decimal expectedPrice)
    {
        var first = ListingWithPrice(100m);
        var second = ListingWithPrice(300m);
        first.Publish();
        second.Publish();
        await _listings.AddAsync(first);
        await _listings.AddAsync(second);

        var result = await Handler().HandleAsync(Query(condition: condition));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(expectedPrice);
        (result.Value.SampleSize).Should().Be(2);
    }

    [Fact]
    public async Task Given_ActiveListingInNewCondition_When_QueryIsGood_Then_AdjustsItDown()
    {
        var active = ListingWithPrice(115m, condition: Condition.New, originalPrice: 230m);
        active.Publish();
        await _listings.AddAsync(active);

        var result = await Handler().HandleAsync(Query(condition: Condition.Good));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(100m);
        (result.Value.Rmse).Should().Be(15m);
        (result.Value.Mode).Should().Be("baseline");
        (result.Value.SampleSize).Should().Be(1);
    }

    [Fact]
    public async Task Given_SuggestPrice_When_OnlyActiveListingsExist_Then_UsesTheirAskingPrices()
    {
        var first = ListingWithPrice(100m);
        var second = ListingWithPrice(300m);
        first.Publish();
        second.Publish();
        await _listings.AddAsync(first);
        await _listings.AddAsync(second);

        var result = await Handler().HandleAsync(Query());

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(200m);
        (result.Value.Rmse).Should().Be(100m);
        (result.Value.SampleSize).Should().Be(2);
    }

    [Fact]
    public async Task Given_SoldAndActiveListings_When_SuggestingPrice_Then_PrefersSoldPrices()
    {
        await _listings.AddAsync(SoldListing(100m));
        var active = ListingWithPrice(900m);
        active.Publish();
        await _listings.AddAsync(active);

        var result = await Handler().HandleAsync(Query());

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(100m);
        (result.Value.Rmse).Should().Be(15m);
        (result.Value.SampleSize).Should().Be(1);
    }

    [Fact]
    public async Task Given_ComparablePriceAtMoneyLimit_When_SuggestingPrice_Then_CapsMaximumAtOneMillion()
    {
        var active = ListingWithPrice(1_000_000m, originalPrice: 1_000_000m);
        active.Publish();
        await _listings.AddAsync(active);

        var result = await Handler().HandleAsync(Query());

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(1_000_000m);
        (result.Value.Rmse).Should().Be(150_000m);
        (result.Value.Min).Should().Be(850_000m);
        (result.Value.Max).Should().Be(1_000_000m);
    }

    [Fact]
    public async Task Given_NewComparablePriceAtMoneyLimit_When_SuggestingPrice_Then_CapsSuggestedPriceAtOneMillion()
    {
        var active = ListingWithPrice(1_000_000m, originalPrice: 1_000_000m);
        active.Publish();
        await _listings.AddAsync(active);

        var result = await Handler().HandleAsync(Query(condition: Condition.New));

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SuggestedPrice).Should().Be(1_000_000m);
        (result.Value.Rmse).Should().Be(150_000m);
        (result.Value.Min).Should().Be(850_000m);
        (result.Value.Max).Should().Be(1_000_000m);
    }

    [Fact]
    public async Task Given_SuggestPrice_When_ComparableListingsAreInAnotherCategory_Then_UsesTheFallback()
    {
        await _listings.AddAsync(SoldListing(100m, Category.Textbooks));

        var result = await Handler().HandleAsync(Query());

        (result.IsSuccess).Should().BeTrue();
        (result.Value.SampleSize).Should().Be(0);
        (result.Value.SuggestedPrice).Should().Be(1463.00m);
    }

    [Fact]
    public async Task Given_SuggestPrice_When_AgeIsOutOfRange_Then_ReturnsValidationError()
    {
        ResultAssert.Failed(
            await Handler().HandleAsync(Query(ageInMonths: -1)),
            ErrorType.Validation,
            "Validation.Invalid");
        ResultAssert.Failed(
            await Handler().HandleAsync(Query(ageInMonths: Listing.MaxAgeInMonths + 1)),
            ErrorType.Validation,
            "Validation.Invalid");
    }

    [Fact]
    public async Task Given_SuggestPrice_When_OriginalPriceIsInvalid_Then_ReturnsValidationError()
    {
        ResultAssert.Failed(
            await Handler().HandleAsync(Query(originalPrice: 0m)),
            ErrorType.Validation,
            "Validation.Invalid");
        ResultAssert.Failed(
            await Handler().HandleAsync(Query(originalPrice: 1_000_001m)),
            ErrorType.Validation,
            "Validation.Invalid");
    }

    [Fact]
    public async Task Given_SuggestPrice_When_CategoryOrConditionIsInvalid_Then_ReturnsValidationError()
    {
        ResultAssert.Failed(
            await Handler().HandleAsync(Query(category: (Category)999)),
            ErrorType.Validation,
            "Validation.Invalid");
        ResultAssert.Failed(
            await Handler().HandleAsync(Query(condition: (Condition)999)),
            ErrorType.Validation,
            "Validation.Invalid");
    }
}
