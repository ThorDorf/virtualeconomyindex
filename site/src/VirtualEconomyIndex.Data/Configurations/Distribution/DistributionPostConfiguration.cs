using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Data.Configurations.Distribution;

/// <summary>
/// Table <c>distribution_posts</c> (data model section 2.6): the log of automated social posts. The columns
/// <c>language_code</c> and <c>hold_notified_at_utc</c> were added by the migration of data model section 2.8
/// (<c>Dat085AddGrowthAndDistribution</c>).
/// </summary>
internal sealed class DistributionPostConfiguration : IEntityTypeConfiguration<DistributionPost>
{
    public void Configure(EntityTypeBuilder<DistributionPost> builder)
    {
        builder.ToTable("distribution_posts");
        builder.HasKey(post => post.Identifier);

        builder.Property(post => post.PostType).HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(post => post.ChannelName).HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(post => post.Text).HasMaxLength(1000).IsRequired();
        builder.Property(post => post.ImageFileName).HasMaxLength(200);
        builder.Property(post => post.AlternativeText).HasMaxLength(1000);
        builder.Property(post => post.TargetUrl).HasMaxLength(500);
        builder.Property(post => post.ReplyText).HasMaxLength(500);
        builder.Property(post => post.LinkTitle).HasMaxLength(200);
        builder.Property(post => post.RelatedEntityType).HasMaxLength(CatalogueColumnTypes.EnumerationLength);
        builder.Property(post => post.ScheduledAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(post => post.State).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(post => post.ApprovalState).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(post => post.HoldReason).HasMaxLength(200);
        builder.Property(post => post.ApprovedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(post => post.ExternalPostIdentifier).HasMaxLength(100);
        builder.Property(post => post.AttemptCount).HasColumnType("tinyint");
        builder.Property(post => post.SentAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(post => post.LastError).HasMaxLength(500);
        builder.Property(post => post.DeduplicationKey).HasMaxLength(190).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(post => post.LanguageCode).HasMaxLength(10).IsRequired().HasDefaultValue("en");
        builder.Property(post => post.HoldNotifiedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(post => post.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(post => post.DeduplicationKey).IsUnique().HasDatabaseName("uq_distribution_posts_deduplication_key");
        builder.HasIndex(post => new { post.State, post.ScheduledAtUtc }).HasDatabaseName("ix_distribution_posts_state_scheduled_at_utc");
        builder.HasIndex(post => new { post.ChannelName, post.SentAtUtc }).HasDatabaseName("ix_distribution_posts_channel_name_sent_at_utc");
    }
}
