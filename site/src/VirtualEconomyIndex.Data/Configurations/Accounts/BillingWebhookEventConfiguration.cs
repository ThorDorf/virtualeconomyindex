using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>billing_webhook_events</c> (data model section 2.6): every event the payment provider sent, once. The
/// unique key has the shortened name of convention 4.
/// </summary>
internal sealed class BillingWebhookEventConfiguration : IEntityTypeConfiguration<BillingWebhookEvent>
{
    public void Configure(EntityTypeBuilder<BillingWebhookEvent> builder)
    {
        builder.ToTable("billing_webhook_events");
        builder.HasKey(webhookEvent => webhookEvent.Identifier);

        builder.Property(webhookEvent => webhookEvent.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(webhookEvent => webhookEvent.ProviderName).HasMaxLength(32).IsRequired();
        builder.Property(webhookEvent => webhookEvent.ProviderEventIdentifier).HasMaxLength(100).IsRequired();
        builder.Property(webhookEvent => webhookEvent.EventType).HasMaxLength(100).IsRequired();
        builder.Property(webhookEvent => webhookEvent.PayloadJson).HasColumnName("payload").HasColumnType(CatalogueColumnTypes.Json).IsRequired();
        builder.Property(webhookEvent => webhookEvent.ProcessedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(webhookEvent => webhookEvent.ProcessingError).HasMaxLength(500);

        builder.HasIndex(webhookEvent => new { webhookEvent.ProviderName, webhookEvent.ProviderEventIdentifier })
            .IsUnique()
            .HasDatabaseName("uq_billing_webhook_events_provider_event");
    }
}
