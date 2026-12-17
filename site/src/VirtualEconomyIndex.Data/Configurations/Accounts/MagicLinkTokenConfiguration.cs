using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>magic_link_tokens</c> (data model section 2.5): one-time sign-in links sent by email.</summary>
internal sealed class MagicLinkTokenConfiguration : IEntityTypeConfiguration<MagicLinkToken>
{
    public void Configure(EntityTypeBuilder<MagicLinkToken> builder)
    {
        builder.ToTable("magic_link_tokens");
        builder.HasKey(token => token.Identifier);

        builder.Property(token => token.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(token => token.Email).HasMaxLength(ApplicationUserConfiguration.IdentityTextLength).IsRequired();
        builder.Property(token => token.TokenHash).HasColumnType(AccountColumnTypes.Hash).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(token => token.ExpiresAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(token => token.ConsumedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(token => token.TokenHash).IsUnique().HasDatabaseName("uq_magic_link_tokens_token_hash");
        builder.HasIndex(token => token.ExpiresAtUtc).HasDatabaseName("ix_magic_link_tokens_expires_at_utc");
        builder.HasIndex(token => token.UserIdentifier).HasDatabaseName("ix_magic_link_tokens_user_identifier");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(token => token.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_magic_link_tokens_user_identifier");
    }
}
