using CampusMarket.Api.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CampusMarket.Api.Infrastructure.Ef.Configurations;

internal sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable(EfSchema.MembersTable);

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedNever();

        // Email is stored already normalized (trimmed, lowercase). NOCASE makes the column - and
        // therefore the unique index below - case-insensitive even for values that bypass Email.Create.
        builder.Property(m => m.Email)
            .HasConversion(new EmailConverter())
            .UseCollation("NOCASE");

        builder.HasIndex(m => m.Email)
            .IsUnique()
            .HasDatabaseName(EfSchema.MemberEmailIndex);
    }
}
