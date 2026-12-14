using CampusMarket.Api.Domain;

namespace CampusMarket.Api.Features.Listings.CreateListing;

/// <summary>Body of POST /api/v1/listings. The seller comes from the authenticated session cookie.</summary>
public sealed record CreateListingRequest(
    string Title,
    Category Category,
    Condition Condition,
    decimal OriginalPrice,
    decimal AskingPrice,
    int AgeInMonths);
