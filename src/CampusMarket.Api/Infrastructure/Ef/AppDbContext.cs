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
/// New databases are created with <c>EnsureCreated</c>; the initializer adds the chat table to
/// databases created before messaging was introduced.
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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfiguration(new ListingConfiguration());
        modelBuilder.ApplyConfiguration(new MemberConfiguration());
        modelBuilder.ApplyConfiguration(new ReservationConfiguration());
        modelBuilder.ApplyConfiguration(new MessageConfiguration());
    }
}
