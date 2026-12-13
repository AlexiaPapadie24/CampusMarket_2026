using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>
/// Optional ML.NET price predictor. Returning <c>null</c> means the model is unavailable and the
/// handler must use the comparable/formula fallback.
/// </summary>
public interface IPriceSuggester
{
    PriceSuggestion? Suggest(Category category, Condition condition, int ageInMonths, decimal listPrice);
}
