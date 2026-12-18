using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Data.Configurations.Distribution;

/// <summary>Table <c>bot_installations</c> (data model section 2.8): a Discord server or Telegram chat the bot was added to.</summary>
internal sealed class BotInstallationConfiguration : IEntityTypeConfiguration<BotInstallation>
{
    public void Configure(EntityTypeBuilder<BotInstallation> builder)
    {
        builder.ToTable("bot_installations");
        builder.HasKey(installation => installation.Identifier);

        builder.Property(installation => installation.Platform).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(installation => installation.ExternalIdentifier).HasMaxLength(32).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(installation => installation.InstalledAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(installation => installation.RemovedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(installation => installation.LastActiveAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(installation => installation.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(installation => new { installation.Platform, installation.ExternalIdentifier })
            .IsUnique()
            .HasDatabaseName("uq_bot_installations_platform_external_identifier");
    }
}
