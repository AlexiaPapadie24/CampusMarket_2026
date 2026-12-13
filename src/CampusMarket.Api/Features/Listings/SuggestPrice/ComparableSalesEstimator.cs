using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>
/// A weighted estimate built from real sold listings. Unlike a plain category average, it gives more
/// weight to sales with the same condition and a similar age and original price.
/// </summary>
public sealed record ComparablePriceEstimate(
    decimal Price,
    decimal StandardDeviation,
    int SampleSize,
    decimal Quality);

/// <summary>
/// Builds comparable-sale estimates from <see cref="ListingStatus.Sold"/> listings and adjusts any
/// market price to the condition requested by the seller.
/// </summary>
public static class ComparableSalesEstimator
{
    private const decimal MaxPrice = 1_000_000m;
    private const double AgeScaleMonths = 24d;
    private const double PriceScale = 0.35d;

    public static ComparablePriceEstimate? Estimate(
        IEnumerable<Listing> listings,
        Category category,
        Condition condition,
        int ageInMonths,
        decimal originalPrice)
    {
        var queryLogPrice = Math.Log((double)Math.Max(1m, originalPrice));
        var weightedPrices = new List<(decimal Price, double Weight)>();

        foreach (var listing in listings)
        {
            if (listing.Category != category ||
                listing.Status != ListingStatus.Sold ||
                listing.SoldPrice is null)
            {
                continue;
            }

            var adjustedPrice = AdjustForCondition(listing.SoldPrice.Amount, listing.Condition, condition);
            var conditionWeight = listing.Condition == condition ? 1d : 0.55d;
            var ageDistance = Math.Abs(listing.AgeInMonths - ageInMonths);
            var ageWeight = 1d / (1d + (ageDistance / AgeScaleMonths));
            var priceDistance = Math.Abs(
                Math.Log((double)Math.Max(1m, listing.OriginalPrice.Amount)) - queryLogPrice);
            var priceWeight = 1d / (1d + (priceDistance / PriceScale));
            var weight = conditionWeight * ageWeight * priceWeight;
            weightedPrices.Add((Math.Clamp(adjustedPrice, 0m, MaxPrice), weight));
        }

        if (weightedPrices.Count == 0)
            return null;

        var totalWeight = weightedPrices.Sum(item => item.Weight);
        var price = weightedPrices.Sum(item => item.Price * (decimal)item.Weight) / (decimal)totalWeight;
        var variance = weightedPrices.Sum(
            item => Math.Pow((double)(item.Price - price), 2) * item.Weight) / totalWeight;
        var standardDeviation = (decimal)Math.Sqrt(variance);
        var quality = (decimal)(totalWeight / weightedPrices.Count);

        return new ComparablePriceEstimate(
            price,
            standardDeviation,
            weightedPrices.Count,
            Math.Min(quality, 1m));
    }

    /// <summary>
    /// Converts a price observed in one condition to the requested condition. Good is the reference
    /// point, so a New item is worth more and a Worn item less than the same Good item.
    /// </summary>
    public static decimal AdjustForCondition(decimal price, Condition from, Condition to)
    {
        var fromFactor = ConditionFactor(from);
        var toFactor = ConditionFactor(to);
        return price * (toFactor / fromFactor);
    }

    private static decimal ConditionFactor(Condition condition) => condition switch
    {
        Condition.New => 1.15m,
        Condition.Worn => 0.70m,
        _ => 1.00m
    };
}
