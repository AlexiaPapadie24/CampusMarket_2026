using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.SuggestPrice;

/// <summary>Body of POST /api/v1/listings/price-suggestion.</summary>
public sealed record SuggestPriceRequest(
    Category Category,
    Condition Condition,
    int AgeInMonths,
    decimal OriginalPrice);
