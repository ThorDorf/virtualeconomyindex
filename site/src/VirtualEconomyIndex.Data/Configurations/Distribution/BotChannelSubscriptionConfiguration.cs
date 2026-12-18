using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Data.Configurations.Distribution;

/// <summary>
/// Table <c>bot_channel_subscriptions</c> (data model section 2.8). <c>last_delivered_post_identifier</c> has no foreign key.
/// The unique key name drops the word "identifier" after "channel" because MySQL allows 64 characters.
/// </summary>
internal sealed class BotChannelSubscriptionConfiguration : IEntityTypeConfiguration<BotChannelSubscription>
{
    public void Configure(EntityTypeBuilder<BotChannelSubscription> builder)
    {
        builder.ToTable("bot_channel_subscriptions");
        builder.HasKey(subscription => subscription.Identifier);

        builder.Property(subscription => subscription.Platform).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(subscription => subscription.ServerIdentifier).HasMaxLength(32).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(subscription => subscription.ChannelIdentifier).HasMaxLength(32).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(subscription => subscription.SubscriptionType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(subscription => subscription.CreatedByIdentifier).HasMaxLength(32).IsRequired();
        builder.Property(subscription => subscription.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(subscription => new { subscription.Platform, subscription.ChannelIdentifier, subscription.SubscriptionType })
            .IsUnique()
            .HasDatabaseName("uq_bot_channel_subscriptions_platform_channel_subscription_type");
    }
}
