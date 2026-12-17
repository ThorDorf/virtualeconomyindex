using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>api_keys</c> (data model section 2.6): keys of the data interface; only the hash is stored.</summary>
internal sealed class ApiKeyConfiguration : IEntityTypeConfiguration<ApiKey>
{
    public void Configure(EntityTypeBuilder<ApiKey> builder)
    {
        builder.ToTable("api_keys");
        builder.HasKey(key => key.Identifier);

        builder.Property(key => key.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(key => key.Name).HasMaxLength(60).IsRequired();
        builder.Property(key => key.KeyPrefix).HasColumnType("char(12)").IsRequired();
        builder.Property(key => key.KeyHash).HasColumnType(AccountColumnTypes.Hash).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(key => key.TierName).HasMaxLength(32).IsRequired();
        builder.Property(key => key.LastUsedOn).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(key => key.RevokedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(key => key.KeyHash).IsUnique().HasDatabaseName("uq_api_keys_key_hash");
        builder.HasIndex(key => key.UserIdentifier).HasDatabaseName("ix_api_keys_user_identifier");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(key => key.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_api_keys_user_identifier");
    }
}
