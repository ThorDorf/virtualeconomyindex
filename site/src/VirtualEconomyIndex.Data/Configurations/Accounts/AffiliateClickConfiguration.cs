using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>affiliate_clicks</c> (data model section 2.6): outbound clicks through <c>/go/{marketplace}/</c>.</summary>
internal sealed class AffiliateClickConfiguration : IEntityTypeConfiguration<AffiliateClick>
{
    public void Configure(EntityTypeBuilder<AffiliateClick> builder)
    {
        builder.ToTable("affiliate_clicks");
        builder.HasKey(click => click.Identifier);

        builder.Property(click => click.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(click => click.ClickedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(click => click.PageType).HasMaxLength(32).IsRequired();
        builder.Property(click => click.Placement).HasMaxLength(32).IsRequired();
        builder.Property(click => click.IsAffiliateLink).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(click => click.AddressHash).HasColumnType(AccountColumnTypes.Hash).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(click => click.CountryCode).HasColumnType("char(2)");
        builder.Property(click => click.DeviceClass).HasConversion<string>().HasMaxLength(16).IsRequired();

        builder.HasIndex(click => new { click.MarketplaceIdentifier, click.ClickedAtUtc })
            .HasDatabaseName("ix_affiliate_clicks_marketplace_identifier_clicked_at_utc");
        builder.HasIndex(click => new { click.ClickedAtUtc, click.CountryCode, click.DeviceClass })
            .HasDatabaseName("ix_affiliate_clicks_clicked_at_utc_country_code_device_class");
        builder.HasIndex(click => click.VariantIdentifier).HasDatabaseName("ix_affiliate_clicks_variant_identifier");

        builder.HasOne<Marketplace>()
            .WithMany()
            .HasForeignKey(click => click.MarketplaceIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_affiliate_clicks_marketplace_identifier");
        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(click => click.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_affiliate_clicks_variant_identifier");
    }
}
