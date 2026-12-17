using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>alert_notification_channels</c> (data model section 2.5): the channels of an alert. Both keys cascade; the
/// key to <c>alerts</c> is declared by <see cref="AlertConfiguration"/>.
/// </summary>
internal sealed class AlertNotificationChannelConfiguration : IEntityTypeConfiguration<AlertNotificationChannel>
{
    public void Configure(EntityTypeBuilder<AlertNotificationChannel> builder)
    {
        builder.ToTable("alert_notification_channels");
        builder.HasKey(channel => new { channel.AlertIdentifier, channel.NotificationChannelIdentifier });

        builder.Property(channel => channel.AlertIdentifier).ValueGeneratedNever();
        builder.Property(channel => channel.NotificationChannelIdentifier).ValueGeneratedNever();

        builder.HasIndex(channel => channel.NotificationChannelIdentifier)
            .HasDatabaseName("ix_alert_notification_channels_notification_channel_identifier");

        builder.HasOne(channel => channel.NotificationChannel)
            .WithMany()
            .HasForeignKey(channel => channel.NotificationChannelIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_alert_notification_channels_notification_channel_identifier");
    }
}
