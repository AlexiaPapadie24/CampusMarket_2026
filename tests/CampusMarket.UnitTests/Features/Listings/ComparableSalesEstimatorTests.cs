using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.ValueObjects;
using CampusMarket.Api.Features.Listings.SuggestPrice;
using FluentAssertions;
using Xunit;

namespace CampusMarket.UnitTests.Features.Listings;

public class ComparableSalesEstimatorTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private static Listing SoldListing(
        decimal soldPrice,
        Condition condition = Condition.Good,
        int ageInMonths = 12,
        decimal originalPrice = 1000m,
        Category category = Category.Laptops)
    {
        var listing = Listing.CreateDraft(
            Guid.NewGuid(),
            "Sold comparable",
            category,
            condition,
            Money.Create(soldPrice).Value,
            Money.Create(originalPrice).Value,
            ageInMonths).Value;
        listing.Publish();
        var reservation = listing.Reserve(Guid.NewGuid(), Now).Value;
        listing.MarkSold(reservation, Money.Create(soldPrice).Value);
        return listing;
    }

    [Fact]
    public void Given_NoSoldListings_When_Estimating_Then_ReturnsNull()
    {
        var active = Listing.CreateDraft(
            Guid.NewGuid(),
            "Active listing",
            Category.Laptops,
            Condition.Good,
            Money.Create(100m).Value,
            Money.Create(1000m).Value,
            12).Value;
        active.Publish();

        var estimate = ComparableSalesEstimator.Estimate(
            [active], Category.Laptops, Condition.Good, 12, 1000m);

        estimate.Should().BeNull();
    }

    [Fact]
    public void Given_IdenticalSoldListings_When_Estimating_Then_ReturnsAverageAndStandardDeviation()
    {
        var listings = new[]
        {
            SoldListing(100m),
            SoldListing(200m)
        };

        var estimate = ComparableSalesEstimator.Estimate(
            listings, Category.Laptops, Condition.Good, 12, 1000m);

        estimate.Should().NotBeNull();
        estimate!.Price.Should().Be(150m);
        estimate.StandardDeviation.Should().Be(50m);
        estimate.SampleSize.Should().Be(2);
        estimate.Quality.Should().Be(1m);
    }

    [Theory]
    [InlineData(Condition.New, 172.5)]
    [InlineData(Condition.Good, 150.0)]
    [InlineData(Condition.Worn, 105.0)]
    public void Given_SoldListingsInGoodCondition_When_RequestingAnotherCondition_Then_AdjustsThePrice(
        Condition condition,
        decimal expectedPrice)
    {
        var listings = new[]
        {
            SoldListing(100m),
            SoldListing(200m)
        };

        var estimate = ComparableSalesEstimator.Estimate(
            listings, Category.Laptops, condition, 12, 1000m);

        estimate.Should().NotBeNull();
        estimate!.Price.Should().Be(expectedPrice);
    }

    [Fact]
    public void Given_OneCloseAndOneDistantSale_When_Estimating_Then_TheCloseSaleWeighsMore()
    {
        var listings = new[]
        {
            SoldListing(100m, ageInMonths: 12),
            SoldListing(300m, ageInMonths: 120)
        };

        var estimate = ComparableSalesEstimator.Estimate(
            listings, Category.Laptops, Condition.Good, 12, 1000m);

        estimate.Should().NotBeNull();
        estimate!.Price.Should().BeGreaterThan(100m);
        estimate.Price.Should().BeLessThan(200m);
        estimate.SampleSize.Should().Be(2);
        estimate.Quality.Should().BeLessThan(1m);
    }
}
