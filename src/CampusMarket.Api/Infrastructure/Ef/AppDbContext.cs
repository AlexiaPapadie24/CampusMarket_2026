using CampusMarket.Api.Domain;
using CampusMarket.Api.Infrastructure.Ef.Configurations;
using Microsoft.EntityFrameworkCore;

namespace CampusMarket.Api.Infrastructure.Ef;

/// <summary>
/// EF Core context for the SQLite provider. Registered as scoped so the repositories and the
/// <see cref="EfUnitOfWork"/> of one request share one context (and therefore one unit of work).
/// The schema is created with <c>EnsureCreated</c> (no migrations).
/// </summary>
public sealed class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Listing> Listings => Set<Listing>();

    public DbSet<Member> Members => Set<Member>();

    public DbSet<Reservation> Reservations => Set<Reservation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new ListingConfiguration());
        modelBuilder.ApplyConfiguration(new MemberConfiguration());
        modelBuilder.ApplyConfiguration(new ReservationConfiguration());
    }
}
