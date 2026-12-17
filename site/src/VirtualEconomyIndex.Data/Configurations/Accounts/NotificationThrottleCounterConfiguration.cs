using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>notification_throttle_counters</c> (data model section 2.5): alert notifications per user, channel type and day.</summary>
internal sealed class NotificationThrottleCounterConfiguration : IEntityTypeConfiguration<NotificationThrottleCounter>
{
    public void Configure(EntityTypeBuilder<NotificationThrottleCounter> builder)
    {
        builder.ToTable("notification_throttle_counters");
        builder.HasKey(counter => new { counter.UserIdentifier, counter.ChannelType, counter.UsageDate });

        builder.Property(counter => counter.UserIdentifier).ValueGeneratedNever();
        builder.Property(counter => counter.ChannelType)
            .HasConversion<string>()
            .HasMaxLength(CatalogueColumnTypes.EnumerationLength)
            .ValueGeneratedNever();
        builder.Property(counter => counter.UsageDate).HasColumnType(CatalogueColumnTypes.Date).ValueGeneratedNever();
        builder.Property(counter => counter.SummarySentAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(counter => counter.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_notification_throttle_counters_user_identifier");
    }
}
