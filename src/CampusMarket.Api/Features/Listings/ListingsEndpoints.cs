using CampusMarket.Api.Features.Listings.CreateListing;
using CampusMarket.Api.Features.Listings.DeleteListing;
using CampusMarket.Api.Features.Listings.GetListingById;
using CampusMarket.Api.Features.Listings.GetListings;
using CampusMarket.Api.Features.Listings.PublishListing;
using CampusMarket.Api.Features.Listings.UpdateListing;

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

        group.MapCreateListingEndpoint();   // POST   /api/listings
        group.MapGetListingsEndpoint();     // GET    /api/listings
        group.MapGetListingByIdEndpoint();  // GET    /api/listings/{id}
        group.MapUpdateListingEndpoint();   // PUT    /api/listings/{id}
        group.MapDeleteListingEndpoint();   // DELETE /api/listings/{id}
        group.MapPublishListingEndpoint();  // POST   /api/listings/{id}/publish

        return app;
    }
}
