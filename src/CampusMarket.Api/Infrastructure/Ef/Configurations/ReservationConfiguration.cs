using CampusMarket.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMarket.Api.Infrastructure.Ef.Configurations;

internal sealed class ReservationConfiguration : IEntityTypeConfiguration<Reservation>
{
    public void Configure(EntityTypeBuilder<Reservation> builder)
    {
        builder.ToTable(EfSchema.ReservationsTable);

        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).ValueGeneratedNever();

        builder.Property(r => r.Status).HasConversion<string>();

        // ListingId and BuyerId are plain columns on purpose: no foreign keys to Listings or
        // Members. The InMemory repositories accept reservations whose listing or buyer is absent,
        // and deleting a listing never touches its reservations. Lookup indexes only (not constraints).
        builder.HasIndex(r => r.ListingId);
        builder.HasIndex(r => r.BuyerId);
    }
}
