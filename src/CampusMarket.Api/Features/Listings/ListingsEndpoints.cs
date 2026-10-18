using CampusMarket.Api.Features.Listings.CreateListing;
using CampusMarket.Api.Features.Listings.GetListingById;
using CampusMarket.Api.Features.Listings.GetListings;

namespace CampusMarket.Api.Features.Listings;

/// <summary>
/// Endpoint group for the Listings resource. Every route inside the group
/// starts with /api/listings, so each slice only declares its relative route.
/// </summary>
public static class ListingsEndpoints
{
    public static IEndpointRouteBuilder MapListingsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/listings");

        group.MapCreateListingEndpoint();   // POST /api/listings
        group.MapGetListingsEndpoint();     // GET  /api/listings
        group.MapGetListingByIdEndpoint();  // GET  /api/listings/{id}

        return app;
    }
}
