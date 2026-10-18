using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.Reservations;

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

    public static WebApplicationBuilder AddPersistence(this WebApplicationBuilder builder)
    {
        var provider = builder.Configuration[ProviderConfigKey] ?? PersistenceProviders.InMemory;

        switch (provider)
        {
            case PersistenceProviders.EfCore:
                // ------------------------------------------------------------------
                // EF Core + SQLite (Infrastructure teammate).
                // Register AppDbContext, the EF repositories and the EF UnitOfWork here
                // and remove the throw below. Example:
                //     builder.Services.AddDbContext<AppDbContext>(...);
                //     builder.Services.AddScoped<IListingRepository, EfListingRepository>();
                //     builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
                // ------------------------------------------------------------------
                throw new NotSupportedException(
                    $"Persistence provider '{PersistenceProviders.EfCore}' is not registered yet. " +
                    "Wire the EF Core repositories in PersistenceServiceCollectionExtensions.AddPersistence.");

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

    // --------------------------------------------------------------------------
    // In-memory persistence (temporary stand-in until EF Core + SQLite lands).
    // Everything is a singleton because the repositories hold in-process state.
    // --------------------------------------------------------------------------
    public static IServiceCollection AddInMemoryPersistence(this IServiceCollection services)
    {
        services.AddSingleton<IListingRepository, InMemoryListingRepository>();
        services.AddSingleton<IMemberRepository, InMemoryMemberRepository>();
        services.AddSingleton<IReservationRepository, InMemoryReservationRepository>();
        services.AddSingleton<IUnitOfWork, InMemoryUnitOfWork>();
        return services;
    }
}
