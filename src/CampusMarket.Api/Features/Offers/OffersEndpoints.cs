using CampusMarket.Api.Common;
using CampusMarket.Api.Features.Offers.GetMyOffers;
using CampusMarket.Api.Features.Offers.MakeOffer;
using CampusMarket.Api.Features.Offers.RespondToOffer;

namespace CampusMarket.Api.Features.Offers;

/// <summary>Endpoint group for price offers. Every route needs a signed-in member.</summary>
public static class OffersEndpoints
{
    public static IEndpointRouteBuilder MapOffersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup(ApiRoutes.Prefix).WithTags("Offers").RequireAuthorization();

        group.MapMakeOfferEndpoint();          // POST /api/v1/listings/{id}/offers
        group.MapRespondToOfferEndpoints();    // POST /api/v1/offers/{id}/accept | reject | counter
        group.MapGetMyOffersEndpoint();        // GET  /api/v1/me/offers

        return app;
    }
}
