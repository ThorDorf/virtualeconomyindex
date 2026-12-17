using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>subscriptions</c> (data model section 2.6): a paid plan at the payment provider. The user key is set to
/// null on account deletion.
/// </summary>
internal sealed class SubscriptionConfiguration : IEntityTypeConfiguration<Subscription>
{
    public void Configure(EntityTypeBuilder<Subscription> builder)
    {
        builder.ToTable("subscriptions");
        builder.HasKey(subscription => subscription.Identifier);

        builder.Property(subscription => subscription.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(subscription => subscription.ProviderName).HasMaxLength(32).IsRequired();
        builder.Property(subscription => subscription.ProviderCustomerIdentifier).HasMaxLength(100).IsRequired();
        builder.Property(subscription => subscription.ProviderSubscriptionIdentifier).HasMaxLength(100).IsRequired();
        builder.Property(subscription => subscription.PlanName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(subscription => subscription.BillingPeriod).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(subscription => subscription.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(subscription => subscription.CurrencyCode).HasMaxLength(10).IsRequired();
        builder.Property(subscription => subscription.CurrentPeriodEndsAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(subscription => subscription.CancelsAtPeriodEnd).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(subscription => subscription.UpdatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(subscription => new { subscription.ProviderName, subscription.ProviderSubscriptionIdentifier })
            .IsUnique()
            .HasDatabaseName("uq_subscriptions_provider_name_provider_subscription_identifier");
        builder.HasIndex(subscription => subscription.UserIdentifier).HasDatabaseName("ix_subscriptions_user_identifier");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(subscription => subscription.UserIdentifier)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_subscriptions_user_identifier");
    }
}
