using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>Read-only input for the price suggestion. Nothing is persisted.</summary>
public sealed record SuggestPriceQuery(
    Category Category,
    Condition Condition,
    int AgeInMonths,
    decimal OriginalPrice);
