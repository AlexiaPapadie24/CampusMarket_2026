using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Listings.ConfirmSale;
using CampusMarket.Api.Features.Listings.CreateListing;
using CampusMarket.Api.Features.Listings.DeleteListing;
using CampusMarket.Api.Features.Listings.GetListingById;
using CampusMarket.Api.Features.Listings.GetListings;
using CampusMarket.Api.Features.Listings.PublishListing;
using CampusMarket.Api.Features.Listings.SuggestPrice;
using CampusMarket.Api.Features.Listings.UnpublishListing;
using CampusMarket.Api.Features.Listings.UpdateListing;

namespace CampusMarket.Api.Features.Listings;

/// <summary>
/// Endpoint group for the Listings resource. Every route inside the group
/// starts with <see cref="ApiRoutes.Prefix"/>/listings, so each slice only declares its relative route.
/// </summary>
public static class ListingsEndpoints
{
    public static IEndpointRouteBuilder MapListingsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.For("/listings"))
            .WithTags("Listings")
            .RequireAuthorization();

        group.MapCreateListingEndpoint();   // POST   /api/v1/listings
        group.MapGetListingsEndpoint();     // GET    /api/v1/listings
        group.MapGetListingByIdEndpoint();  // GET    /api/v1/listings/{id}
        group.MapUpdateListingEndpoint();   // PUT    /api/v1/listings/{id}
        group.MapDeleteListingEndpoint();   // DELETE /api/v1/listings/{id}
        group.MapPublishListingEndpoint();  // POST   /api/v1/listings/{id}/publish
        group.MapUnpublishListingEndpoint(); // POST  /api/v1/listings/{id}/unpublish
        group.MapConfirmSaleEndpoint();     // POST   /api/v1/listings/{id}/confirm-sale
        group.MapSuggestPriceEndpoint();    // POST   /api/v1/listings/price-suggestion

        return app;
    }
}
