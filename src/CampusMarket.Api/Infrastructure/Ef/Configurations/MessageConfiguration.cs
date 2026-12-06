using CampusMarket.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMarket.Api.Infrastructure.Ef.Configurations;

internal sealed class MessageConfiguration : IEntityTypeConfiguration<Message>
{
    public void Configure(EntityTypeBuilder<Message> builder)
    {
        builder.ToTable(EfSchema.MessagesTable);

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        builder.Property(m => m.Body)
            .IsRequired()
            .HasMaxLength(Message.MaxLength);

        builder.Property(m => m.ReadAt);

        builder.HasIndex(m => m.ListingId);
        builder.HasIndex(m => m.SenderId);
        builder.HasIndex(m => m.RecipientId);
    }
}
