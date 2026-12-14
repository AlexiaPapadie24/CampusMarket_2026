using CampusMarket.Api.Common;
using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Domain;
using CampusMarket.Api.Domain.Listings;

namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>
/// Price suggester. It first asks the ML.NET model loaded at startup; that model is trained on
/// sold listings. When the model is not available, it falls back to real comparable sold prices,
/// then active asking prices, and finally a deterministic formula based on the original price,
/// condition and age. All comparable prices are adjusted to the requested condition, so changing
/// the condition always changes the suggestion.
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
            var modelPrice = Math.Clamp(modelSuggestion.SuggestedPrice, 0m, MaxPrice);
            var modelRmse = Math.Clamp(modelSuggestion.Rmse, 1m, MaxPrice);

            return Result<SuggestPriceResponse>.Success(
                CreateResponse(modelPrice, modelRmse, ModelMode, 0));
        }

        // The model is unavailable: use real sales, then active asking prices, then the formula.
        var all = await _listings.GetAllAsync(cancellationToken);
        var comparable = ComparableSalesEstimator.Estimate(
            all,
            query.Category,
            query.Condition,
            query.AgeInMonths,
            query.OriginalPrice);

        if (comparable is not null)
        {
            var comparableRmse = comparable.SampleSize > 1
                ? comparable.StandardDeviation
                : comparable.Price * DefaultErrorRatio;

            return Result<SuggestPriceResponse>.Success(
                CreateResponse(comparable.Price, comparableRmse, BaselineMode, comparable.SampleSize));
        }

        var activePrices = all
            .Where(listing => listing.Category == query.Category && listing.Status == ListingStatus.Active)
            .Select(listing => Math.Min(
                MaxPrice,
                ComparableSalesEstimator.AdjustForCondition(
                    listing.AskingPrice.Amount,
                    listing.Condition,
                    query.Condition)))
            .ToList();

        var sampleSize = activePrices.Count;
        var suggestedPrice = sampleSize > 0
            ? activePrices.Average()
            : EstimateFromOriginalPrice(query.OriginalPrice, query.Condition, query.AgeInMonths);
        var rmse = sampleSize > 1
            ? StandardDeviation(activePrices, suggestedPrice)
            : suggestedPrice * DefaultErrorRatio;

        return Result<SuggestPriceResponse>.Success(
            CreateResponse(suggestedPrice, rmse, BaselineMode, sampleSize));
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

    private static SuggestPriceResponse CreateResponse(
        decimal suggestedPrice,
        decimal rmse,
        string mode,
        int sampleSize)
    {
        suggestedPrice = Round(Math.Clamp(suggestedPrice, 0m, MaxPrice));
        rmse = Round(Math.Clamp(rmse, 1m, MaxPrice));

        return new SuggestPriceResponse(
            suggestedPrice,
            Round(Math.Max(0m, suggestedPrice - rmse)),
            Round(Math.Min(MaxPrice, suggestedPrice + rmse)),
            rmse,
            mode,
            sampleSize);
    }

    private static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);
}
