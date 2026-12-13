using CampusMarket.Api.Domain;
using CampusMarket.Api.Infrastructure.Ef.Configurations;
using CampusMarket.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// EF Core context for the SQLite provider. Registered as scoped so the repositories and the
/// <see cref="EfUnitOfWork"/> of one request share one context (and therefore one unit of work).
/// The hosted database initializer applies the versioned EF Core migrations at startup.
/// </summary>
public sealed class AppDbContext : IdentityDbContext<CampusMarketIdentityUser, IdentityRole<Guid>, Guid>
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<Member> Members => Set<Member>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    public DbSet<Message> Messages => Set<Message>();

    public DbSet<Offer> Offers => Set<Offer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new ListingConfiguration());
        modelBuilder.ApplyConfiguration(new MemberConfiguration());
        modelBuilder.ApplyConfiguration(new ReservationConfiguration());
        modelBuilder.ApplyConfiguration(new MessageConfiguration());
        modelBuilder.ApplyConfiguration(new OfferConfiguration());
    }
}
