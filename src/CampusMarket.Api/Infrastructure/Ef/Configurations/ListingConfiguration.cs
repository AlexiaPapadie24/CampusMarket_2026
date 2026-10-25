using CampusMarket.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMarket.Api.Infrastructure.Ef.Configurations;

internal sealed class ListingConfiguration : IEntityTypeConfiguration<Listing>
{
    public void Configure(EntityTypeBuilder<Listing> builder)
    {
        builder.ToTable(EfSchema.ListingsTable);

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedNever();

        // Enums are stored as their names.
        builder.Property(l => l.Category).HasConversion<string>();
        builder.Property(l => l.Condition).HasConversion<string>();
        builder.Property(l => l.Status).HasConversion<string>();

        // Money keeps decimal precision (stored as exact TEXT by the SQLite provider).
        builder.Property(l => l.AskingPrice).HasConversion(new MoneyConverter()).HasPrecision(18, 2);
        builder.Property(l => l.OriginalPrice).HasConversion(new MoneyConverter()).HasPrecision(18, 2);
        builder.Property(l => l.SoldPrice).HasConversion(new NullableMoneyConverter()).HasPrecision(18, 2);

        // Optimistic concurrency (R8): the domain increments Version on every state change and
        // EF compares the originally loaded value, so a stale write affects zero rows.
        builder.Property(l => l.Version).IsConcurrencyToken();

        // The reservation collection is domain-owned runtime state. Reservations are persisted
        // through IReservationRepository and deliberately NOT related to Listing here: a
        // relationship would create a foreign key (and cascade deletes), which would change what
        // the InMemory repositories allow.
        builder.Ignore(l => l.Reservations);
        builder.Ignore(l => l.CurrentReservation);
        builder.Ignore(l => l.IsEditable);
    }
}
