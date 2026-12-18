using VirtualEconomyIndex.Domain.Catalogue;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Data.Configurations.Distribution;

/// <summary>Table <c>bot_watches</c> (data model section 2.8): price watches of a Telegram chat that is not linked to an account.</summary>
internal sealed class BotWatchConfiguration : IEntityTypeConfiguration<BotWatch>
{
    public void Configure(EntityTypeBuilder<BotWatch> builder)
    {
        builder.ToTable("bot_watches");
        builder.HasKey(watch => watch.Identifier);

        builder.Property(watch => watch.Platform).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(watch => watch.ChatIdentifier).HasMaxLength(32).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(watch => watch.ConditionType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(watch => watch.ThresholdValue).HasPrecision(18, 4);
        builder.Property(watch => watch.LastTriggeredAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(watch => watch.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(watch => new { watch.Platform, watch.ChatIdentifier }).HasDatabaseName("ix_bot_watches_platform_chat_identifier");
        builder.HasIndex(watch => watch.VariantIdentifier).HasDatabaseName("ix_bot_watches_variant_identifier");

        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(watch => watch.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_bot_watches_variant_identifier");
    }
}
