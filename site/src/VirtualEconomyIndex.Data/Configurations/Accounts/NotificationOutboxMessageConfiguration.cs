using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>notification_outbox</c> (data model section 2.5): notifications waiting to be sent, one row per channel.</summary>
internal sealed class NotificationOutboxMessageConfiguration : IEntityTypeConfiguration<NotificationOutboxMessage>
{
    public void Configure(EntityTypeBuilder<NotificationOutboxMessage> builder)
    {
        builder.ToTable("notification_outbox");
        builder.HasKey(message => message.Identifier);

        builder.Property(message => message.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(message => message.ChannelType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(message => message.RecipientAddress).HasMaxLength(1000).IsRequired();
        builder.Property(message => message.TemplateName).HasMaxLength(64).IsRequired();
        builder.Property(message => message.PayloadJson).HasColumnName("payload").HasColumnType(CatalogueColumnTypes.Json).IsRequired();
        builder.Property(message => message.DeduplicationKey).HasMaxLength(190).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(message => message.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(message => message.AttemptCount).HasColumnType(AccountColumnTypes.SmallCounter);
        builder.Property(message => message.NextAttemptAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(message => message.SentAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(message => message.LastError).HasMaxLength(500);

        builder.HasIndex(message => message.DeduplicationKey).IsUnique().HasDatabaseName("uq_notification_outbox_deduplication_key");
        builder.HasIndex(message => new { message.Status, message.NextAttemptAtUtc }).HasDatabaseName("ix_notification_outbox_status_next_attempt_at_utc");
        builder.HasIndex(message => message.UserIdentifier).HasDatabaseName("ix_notification_outbox_user_identifier");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(message => message.UserIdentifier)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_notification_outbox_user_identifier");
    }
}
