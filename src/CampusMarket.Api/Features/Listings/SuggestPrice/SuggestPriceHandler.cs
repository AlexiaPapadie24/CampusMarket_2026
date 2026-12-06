using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;

namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>
/// Price suggester. It first asks the ML.NET model loaded at startup. When the model is not
/// available, it falls back to sold prices for the category, then active asking prices, and finally
/// a deterministic formula based on the original price, condition and age. Comparable prices are
/// adjusted to the requested condition, so changing the condition always changes the suggestion.
/// </summary>
public sealed class SuggestPriceHandler : IQueryHandler<SuggestPriceQuery, SuggestPriceResponse>
{
    private const decimal DefaultErrorRatio = 0.15m;
    private const decimal MaxPrice = 1_000_000m;
    private const string ModelMode = "model";
    private const string BaselineMode = "baseline";

    private readonly IListingRepository _listings;
    private readonly IPriceSuggester _priceSuggester;

    public SuggestPriceHandler(IListingRepository listings, IPriceSuggester priceSuggester)
    {
        _listings = listings;
        _priceSuggester = priceSuggester;
    }

    public async Task<Result<SuggestPriceResponse>> HandleAsync(
        SuggestPriceQuery query,
        CancellationToken cancellationToken = default)
    {
        var errors = Validate(query);
        if (errors.Count > 0)
            return Result<SuggestPriceResponse>.Failure(Error.Validation(string.Join(" ", errors)));

        var modelSuggestion = _priceSuggester.Suggest(
            query.Category,
            query.Condition,
            query.AgeInMonths,
            query.OriginalPrice);

        if (modelSuggestion is not null)
        {
            var modelPrice = Round(Math.Clamp(modelSuggestion.SuggestedPrice, 0m, MaxPrice));
            var modelRmse = Round(Math.Clamp(modelSuggestion.Rmse, 1m, MaxPrice));

            return Result<SuggestPriceResponse>.Success(new SuggestPriceResponse(
                modelPrice,
                Round(Math.Max(0m, modelPrice - modelRmse)),
                Round(Math.Min(MaxPrice, modelPrice + modelRmse)),
                modelRmse,
                ModelMode,
                0));
        }

        var all = await _listings.GetAllAsync(cancellationToken);

        var soldPrices = all
            .Where(l => l.Category == query.Category && l.Status == ListingStatus.Sold && l.SoldPrice is not null)
            .Select(l => l.SoldPrice!.Amount)
            .ToList();

        var comparablePrices = soldPrices.Count > 0
            ? soldPrices
            : all
                .Where(l => l.Category == query.Category && l.Status == ListingStatus.Active)
                .Select(l => l.AskingPrice.Amount)
                .ToList();

        var sampleSize = comparablePrices.Count;
        var conditionAdjustment = ConditionAdjustment(query.Condition);
        var adjustedComparablePrices = comparablePrices
            .Select(price => Math.Min(MaxPrice, price * conditionAdjustment))
            .ToList();

        var marketAverage = sampleSize > 0 ? adjustedComparablePrices.Average() : 0m;
        var suggestedPrice = sampleSize > 0
            ? marketAverage
            : EstimateFromOriginalPrice(query.OriginalPrice, query.Condition, query.AgeInMonths);

        var errorBaseline = sampleSize > 0 ? marketAverage : suggestedPrice;
        var rmse = sampleSize > 1
            ? StandardDeviation(adjustedComparablePrices, marketAverage)
            : errorBaseline * DefaultErrorRatio;

        suggestedPrice = Round(suggestedPrice);
        rmse = Round(Math.Max(rmse, 1m));

        return Result<SuggestPriceResponse>.Success(new SuggestPriceResponse(
            suggestedPrice,
            Round(Math.Max(0m, suggestedPrice - rmse)),
            Round(Math.Min(MaxPrice, suggestedPrice + rmse)),
            rmse,
            BaselineMode,
            sampleSize));
    }

    private static List<string> Validate(SuggestPriceQuery query)
    {
        var errors = new List<string>();

        if (!Enum.IsDefined(query.Category))
            errors.Add("Category is invalid.");

        if (!Enum.IsDefined(query.Condition))
            errors.Add("Condition is invalid.");

        if (query.AgeInMonths < 0 || query.AgeInMonths > Listing.MaxAgeInMonths)
            errors.Add($"Age must be between 0 and {Listing.MaxAgeInMonths} months.");

        if (query.OriginalPrice <= 0)
            errors.Add("Original price must be greater than zero.");
        else if (query.OriginalPrice > MaxPrice)
            errors.Add("Original price is too large.");

        return errors;
    }

    /// <summary>
    /// Comparable prices are adjusted to the requested condition, using <see cref="Condition.Good"/>
    /// as the reference point. This keeps the condition relevant even when the category already has
    /// sold or active comparables.
    /// </summary>
    private static decimal ConditionAdjustment(Condition condition) => condition switch
    {
        Condition.New => 1.15m,
        Condition.Worn => 0.70m,
        _ => 1.00m
    };

    private static decimal EstimateFromOriginalPrice(decimal originalPrice, Condition condition, int ageInMonths)
    {
        var conditionFactor = condition switch
        {
            Condition.New => 0.75m,
            Condition.Worn => 0.35m,
            _ => 0.55m
        };

        var depreciation = Math.Max(0.10m, 1m - (0.01m * ageInMonths));
        return originalPrice * conditionFactor * depreciation;
    }

    private static decimal StandardDeviation(List<decimal> values, decimal mean)
    {
        var variance = values.Sum(value => (value - mean) * (value - mean)) / values.Count;
        return (decimal)Math.Sqrt((double)variance);
    }

    private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
