using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.CreateListing;

/// <summary>Body of POST /api/v1/listings. No authentication in scope, so the seller id travels in the body.</summary>
public sealed record CreateListingRequest(
    Guid SellerId,
    string Title,
    Category Category,
    Condition Condition,
    decimal OriginalPrice,
    decimal AskingPrice,
    int AgeInMonths);
