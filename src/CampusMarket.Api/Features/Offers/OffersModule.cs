using CampusMarket.Api.Common.Cqrs;
using CampusMarket.Api.Features.Offers.GetMyOffers;
using CampusMarket.Api.Features.Offers.MakeOffer;
using CampusMarket.Api.Features.Offers.RespondToOffer;

namespace CampusMarket.Api.Features.Offers;

/// <summary>Registers every Offers handler against its CQRS interface.</summary>
public static class OffersModule
{
    public static IServiceCollection AddOffersHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<MakeOfferCommand, OfferResponse>, MakeOfferHandler>();
        services.AddScoped<ICommandHandler<RespondToOfferCommand, OfferResponse>, RespondToOfferHandler>();
        services.AddScoped<IQueryHandler<GetMyOffersQuery, IReadOnlyList<OfferResponse>>, GetMyOffersHandler>();
        return services;
    }
}
