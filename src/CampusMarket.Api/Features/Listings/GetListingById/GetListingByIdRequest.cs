namespace CampusMarket.Api.Features.Listings.GetListingById;

/// <summary>Route values of GET /api/v1/listings/{id}, bound with [AsParameters].</summary>
public sealed record GetListingByIdRequest(Guid Id);
