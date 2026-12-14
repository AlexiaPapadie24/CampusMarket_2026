using CampusMarket.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMarket.Api.Infrastructure.Ef.Configurations;

internal sealed class OfferConfiguration : IEntityTypeConfiguration<Offer>
{
    public void Configure(EntityTypeBuilder<Offer> builder)
    {
        builder.ToTable(EfSchema.OffersTable);

        builder.HasKey(o => o.Id);
        builder.Property(o => o.Id).ValueGeneratedNever();

        builder.Property(o => o.Amount).HasPrecision(18, 2);
        builder.Property(o => o.CounterAmount).HasPrecision(18, 2);
        builder.Property(o => o.Status).HasConversion<string>();

        // Computed from the other columns, never stored.
        builder.Ignore(o => o.IsOpen);
        builder.Ignore(o => o.WaitingFor);
        builder.Ignore(o => o.AgreedPrice);

        // Plain columns, like Reservations: no foreign keys, lookup indexes only.
        builder.HasIndex(o => o.ListingId);
        builder.HasIndex(o => o.BuyerId);
        builder.HasIndex(o => o.SellerId);
    }
}
