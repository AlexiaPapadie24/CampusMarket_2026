using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.UpdateListing;

/// <summary>
/// Body of PUT /api/v1/listings/{id}. SellerId, Status and SoldPrice are intentionally absent:
/// they can never change through this slice.
/// </summary>
public sealed record UpdateListingRequest(
    string Title,
    Category Category,
    Condition Condition,
    decimal AskingPrice,
    decimal OriginalPrice,
    int AgeInMonths);
