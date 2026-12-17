using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Pricing;

/// <summary>
/// Table <c>marketplaces</c> (data model section 2.2). Rows are upserted from configuration by
/// <c>MarketplaceConfigurationSyncJob</c>; the migration seeds none.
/// </summary>
internal sealed class MarketplaceConfiguration : IEntityTypeConfiguration<Marketplace>
{
    public void Configure(EntityTypeBuilder<Marketplace> builder)
    {
        builder.ToTable("marketplaces");
        builder.HasKey(marketplace => marketplace.Identifier);

        builder.Property(marketplace => marketplace.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(marketplace => marketplace.ConnectorName).HasMaxLength(50).IsRequired();
        builder.Property(marketplace => marketplace.Slug).HasMaxLength(80).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(marketplace => marketplace.Name).HasMaxLength(100).IsRequired();
        builder.Property(marketplace => marketplace.WebsiteUrl).HasMaxLength(255).IsRequired();
        builder.Property(marketplace => marketplace.MarketplaceType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(marketplace => marketplace.IsEnabled).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(marketplace => marketplace.IsDisplayed).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(marketplace => marketplace.IncludesInReferencePrice).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(marketplace => marketplace.AllowsApiRedistribution).HasColumnType(CatalogueColumnTypes.Boolean).HasDefaultValue(false);
        builder.Property(marketplace => marketplace.PermissionStatus).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();

        builder.HasIndex(marketplace => marketplace.ConnectorName).IsUnique().HasDatabaseName("uq_marketplaces_connector_name");
        builder.HasIndex(marketplace => marketplace.Slug).IsUnique().HasDatabaseName("uq_marketplaces_slug");
        builder.HasIndex(marketplace => marketplace.QuoteCurrencyIdentifier).HasDatabaseName("ix_marketplaces_quote_currency_identifier");

        builder.HasOne(marketplace => marketplace.QuoteCurrency)
            .WithMany()
            .HasForeignKey(marketplace => marketplace.QuoteCurrencyIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_marketplaces_quote_currency_identifier");
    }
}
