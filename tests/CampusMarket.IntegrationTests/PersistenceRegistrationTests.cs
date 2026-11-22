using CampusMarket.Api.Domain.Listings;
using CampusMarket.Api.Domain.Members;
using CampusMarket.Api.Domain.Reservations;
using CampusMarket.Api.Infrastructure;
using CampusMarket.Api.Infrastructure.Ef;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace CampusMarket.IntegrationTests;

/// <summary>
/// Tests the persistence registration switches in <see cref="PersistenceServiceCollectionExtensions"/>.
/// They are composition-root code, so they live in the integration scope rather than the unit scope.
/// </summary>
public sealed class PersistenceRegistrationTests
{
    [Fact]
    public void Given_InMemoryProvider_When_AddingPersistence_Then_RegistersSingletonRepositories()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration[PersistenceServiceCollectionExtensions.ProviderConfigKey] =
            PersistenceProviders.InMemory;

        builder.AddPersistence();

        Assert.Contains(builder.Services, d =>
            d.ServiceType == typeof(IListingRepository) && d.Lifetime == ServiceLifetime.Singleton);
        Assert.Contains(builder.Services, d =>
            d.ServiceType == typeof(IMemberRepository) && d.Lifetime == ServiceLifetime.Singleton);
        Assert.Contains(builder.Services, d =>
            d.ServiceType == typeof(IReservationRepository) && d.Lifetime == ServiceLifetime.Singleton);
        Assert.Contains(builder.Services, d =>
            d.ServiceType == typeof(IUnitOfWork) && d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void Given_NoProvider_When_AddingPersistence_Then_DefaultsToInMemory()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration.Sources.Clear();

        builder.AddPersistence();

        Assert.Contains(builder.Services, d =>
            d.ServiceType == typeof(IUnitOfWork) && d.Lifetime == ServiceLifetime.Singleton);
    }

    [Fact]
    public void Given_UnknownProvider_When_AddingPersistence_Then_ThrowsWithAllowedValues()
    {
        var builder = WebApplication.CreateBuilder();
        builder.Configuration[PersistenceServiceCollectionExtensions.ProviderConfigKey] = "SqlServer";

        var exception = Assert.Throws<InvalidOperationException>(() => builder.AddPersistence());

        Assert.Contains("Unknown persistence provider 'SqlServer'", exception.Message);
        Assert.Contains(PersistenceProviders.InMemory, exception.Message);
        Assert.Contains(PersistenceProviders.EfCore, exception.Message);
    }

    [Fact]
    public void Given_MissingConnectionString_When_AddingEfCorePersistence_Then_UsesDefaultDatabase()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();

        services.AddEfCorePersistence(configuration);

        Assert.Contains(services, d => d.ServiceType == typeof(DbContextOptions<AppDbContext>));
        Assert.Contains(services, d =>
            d.ServiceType == typeof(IListingRepository) && d.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, d =>
            d.ServiceType == typeof(IMemberRepository) && d.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, d =>
            d.ServiceType == typeof(IReservationRepository) && d.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, d =>
            d.ServiceType == typeof(IUnitOfWork) && d.Lifetime == ServiceLifetime.Scoped);
        Assert.Contains(services, d =>
            d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(EfDatabaseInitializer));
    }
}
