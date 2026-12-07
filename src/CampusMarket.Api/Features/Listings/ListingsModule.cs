using CampusMarket.Api.Common.Cqrs;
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

/// <summary>Registers every Listings handler against its CQRS interface.</summary>
public static class ListingsModule
{
    public static IServiceCollection AddListingsHandlers(this IServiceCollection services)
    {
        services.AddScoped<ICommandHandler<CreateListingCommand, CreateListingResponse>, CreateListingHandler>();
        services.AddScoped<ICommandHandler<UpdateListingCommand, UpdateListingResponse>, UpdateListingHandler>();
        services.AddScoped<ICommandHandler<DeleteListingCommand>, DeleteListingHandler>();
        services.AddScoped<ICommandHandler<PublishListingCommand, PublishListingResponse>, PublishListingHandler>();
        services.AddScoped<ICommandHandler<UnpublishListingCommand, UnpublishListingResponse>, UnpublishListingHandler>();
        services.AddScoped<ICommandHandler<ConfirmSaleCommand, ConfirmSaleResponse>, ConfirmSaleHandler>();
        services.AddScoped<IQueryHandler<GetListingByIdQuery, GetListingByIdResponse>, GetListingByIdHandler>();
        services.AddScoped<IQueryHandler<GetListingsQuery, GetListingsResponse>, GetListingsHandler>();
        services.AddSingleton<IPriceSuggester, MlNetPriceSuggester>();
        services.AddScoped<IQueryHandler<SuggestPriceQuery, SuggestPriceResponse>, SuggestPriceHandler>();
        return services;
    }
}
