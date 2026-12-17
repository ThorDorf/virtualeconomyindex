using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>alerts</c> (data model section 2.5): a price or index alert on exactly one variant or index. Its channels
/// are rows of <c>alert_notification_channels</c>. The database defaults exist for SQL written by hand; Entity
/// Framework Core always writes the property value (<c>ValueGeneratedNever</c>), so a <c>false</c> or <c>0</c> set in
/// code is stored as set.
/// </summary>
internal sealed class AlertConfiguration : IEntityTypeConfiguration<Alert>
{
    /// <summary>Default of <c>cooldown_minutes</c> (data model section 2.5, <c>Alerts:DefaultCooldownMinutes</c>).</summary>
    public const int DefaultCooldownMinutes = 1440;

    public void Configure(EntityTypeBuilder<Alert> builder)
    {
        builder.ToTable(
            "alerts",
            table => table.HasCheckConstraint(
                "ck_alerts_exactly_one_target",
                "(variant_identifier IS NULL) <> (index_identifier IS NULL)"));
        builder.HasKey(alert => alert.Identifier);

        builder.Property(alert => alert.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(alert => alert.PriceBasis)
            .HasConversion<string>()
            .HasMaxLength(16)
            .IsRequired()
            .HasDefaultValue(AlertPriceBasis.ReferencePrice)
            .ValueGeneratedNever();
        builder.Property(alert => alert.ConditionType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(alert => alert.WindowKey).HasMaxLength(8);
        builder.Property(alert => alert.IsRepeating).HasColumnType(CatalogueColumnTypes.Boolean).HasDefaultValue(false).ValueGeneratedNever();
        builder.Property(alert => alert.CooldownMinutes).HasDefaultValue(DefaultCooldownMinutes).ValueGeneratedNever();
        builder.Property(alert => alert.IsEnabled).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(alert => alert.State).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(alert => alert.PauseReason).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength);
        builder.Property(alert => alert.IsArmed).HasColumnType(CatalogueColumnTypes.Boolean).HasDefaultValue(true).ValueGeneratedNever();
        builder.Property(alert => alert.CooldownEndsAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(alert => alert.LastTriggeredAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(alert => alert.TriggerCount).HasDefaultValue(0).ValueGeneratedNever();

        builder.HasIndex(alert => alert.UserIdentifier).HasDatabaseName("ix_alerts_user_identifier");
        builder.HasIndex(alert => new { alert.IsEnabled, alert.VariantIdentifier }).HasDatabaseName("ix_alerts_is_enabled_variant_identifier");
        builder.HasIndex(alert => alert.VariantIdentifier).HasDatabaseName("ix_alerts_variant_identifier");
        builder.HasIndex(alert => alert.IndexIdentifier).HasDatabaseName("ix_alerts_index_identifier");
        builder.HasIndex(alert => alert.MarketplaceIdentifier).HasDatabaseName("ix_alerts_marketplace_identifier");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(alert => alert.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_alerts_user_identifier");
        builder.HasOne<ItemVariant>()
            .WithMany()
            .HasForeignKey(alert => alert.VariantIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_alerts_variant_identifier");
        builder.HasOne<MarketIndex>()
            .WithMany()
            .HasForeignKey(alert => alert.IndexIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_alerts_index_identifier");
        builder.HasOne<Marketplace>()
            .WithMany()
            .HasForeignKey(alert => alert.MarketplaceIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_alerts_marketplace_identifier");
        builder.HasMany(alert => alert.NotificationChannels)
            .WithOne()
            .HasForeignKey(channel => channel.AlertIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_alert_notification_channels_alert_identifier");
    }
}
