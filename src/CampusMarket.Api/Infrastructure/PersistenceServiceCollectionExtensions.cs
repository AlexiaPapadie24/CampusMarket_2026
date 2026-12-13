using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.Messages;
using CampusMarket.Api.Domain.Offers;
using CampusMarket.Api.Domain.Reservations;
using CampusMarket.Api.Infrastructure.Ef;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Api.Infrastructure;

/// <summary>Known values of the <c>Persistence:Provider</c> configuration key.</summary>
public static class PersistenceProviders
{
    public const string InMemory = "InMemory";
    public const string EfCore = "EfCore";
}

/// <summary>
/// Registers the persistence stack. The provider is selected from
/// <c>Persistence:Provider</c> in appsettings.json and defaults to InMemory.
/// This is the single place the team has to touch to swap to EF Core.
/// </summary>
public static class PersistenceServiceCollectionExtensions
{
    public const string ProviderConfigKey = "Persistence:Provider";

    /// <summary>Name under <c>ConnectionStrings</c> (configuration key <c>ConnectionStrings:CampusMarket</c>).</summary>
    public const string ConnectionStringName = "CampusMarket";

    /// <summary>Used when <c>ConnectionStrings:CampusMarket</c> is missing or blank.</summary>
    public const string DefaultConnectionString = "Data Source=campusmarket.db";

    public static WebApplicationBuilder AddPersistence(this WebApplicationBuilder builder)
    {
        var provider = builder.Configuration[ProviderConfigKey] ?? PersistenceProviders.InMemory;

        switch (provider)
        {
            case PersistenceProviders.EfCore:
                builder.Services.AddEfCorePersistence(builder.Configuration);
                break;

            case PersistenceProviders.InMemory:
                builder.Services.AddInMemoryPersistence();
                break;

            default:
                throw new InvalidOperationException(
                    $"Unknown persistence provider '{provider}'. " +
                    $"Use '{PersistenceProviders.InMemory}' or '{PersistenceProviders.EfCore}'.");
        }

        return builder;
    }

    public static IServiceCollection AddEfCorePersistence(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
            connectionString = DefaultConnectionString;

        services.AddDbContext<AppDbContext>(
            options => options.UseSqlite(connectionString),
            ServiceLifetime.Scoped,
            ServiceLifetime.Scoped);

        services.AddScoped<IListingRepository, EfListingRepository>();
        services.AddScoped<IMemberRepository, EfMemberRepository>();
        services.AddScoped<IReservationRepository, EfReservationRepository>();
        services.AddScoped<IMessageRepository, EfMessageRepository>();
        services.AddScoped<IOfferRepository, EfOfferRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();

        services.AddHostedService<EfDatabaseInitializer>();
        return services;
    }

    // --------------------------------------------------------------------------
    // In-memory persistence for quick demos and the default API configuration.
    // Everything is a singleton because the repositories hold in-process state.
    // --------------------------------------------------------------------------
    public static IServiceCollection AddInMemoryPersistence(this IServiceCollection services)
    {
        services.AddSingleton<IListingRepository, InMemoryListingRepository>();
        services.AddSingleton<IMemberRepository, InMemoryMemberRepository>();
        services.AddSingleton<IReservationRepository, InMemoryReservationRepository>();
        services.AddSingleton<IMessageRepository, InMemoryMessageRepository>();
        services.AddSingleton<IOfferRepository, InMemoryOfferRepository>();
        services.AddSingleton<IUnitOfWork, InMemoryUnitOfWork>();
        return services;
    }
}
