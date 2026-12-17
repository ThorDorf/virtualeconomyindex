using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>alert_events</c> (data model section 2.5): one row per alert trigger and cooldown bucket. The events are
/// owned by the alert, so they cascade with it (and with the user, whose deletion cascades to the alert).
/// </summary>
internal sealed class AlertEventConfiguration : IEntityTypeConfiguration<AlertEvent>
{
    public void Configure(EntityTypeBuilder<AlertEvent> builder)
    {
        builder.ToTable("alert_events");
        builder.HasKey(alertEvent => alertEvent.Identifier);

        builder.Property(alertEvent => alertEvent.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(alertEvent => alertEvent.TriggerBucketUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(alertEvent => new { alertEvent.AlertIdentifier, alertEvent.TriggerBucketUtc })
            .IsUnique()
            .HasDatabaseName("uq_alert_events_alert_identifier_trigger_bucket_utc");
        builder.HasIndex(alertEvent => alertEvent.NotificationOutboxIdentifier)
            .HasDatabaseName("ix_alert_events_notification_outbox_identifier");

        builder.HasOne<Alert>()
            .WithMany()
            .HasForeignKey(alertEvent => alertEvent.AlertIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_alert_events_alert_identifier");
        builder.HasOne<NotificationOutboxMessage>()
            .WithMany()
            .HasForeignKey(alertEvent => alertEvent.NotificationOutboxIdentifier)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_alert_events_notification_outbox_identifier");
    }
}
