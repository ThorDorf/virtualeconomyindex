using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>notification_channels</c> (data model section 2.5): where a user receives alerts.</summary>
internal sealed class NotificationChannelConfiguration : IEntityTypeConfiguration<NotificationChannel>
{
    public void Configure(EntityTypeBuilder<NotificationChannel> builder)
    {
        builder.ToTable("notification_channels");
        builder.HasKey(channel => channel.Identifier);

        builder.Property(channel => channel.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(channel => channel.ChannelType).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(channel => channel.Address).HasMaxLength(1000).IsRequired();
        builder.Property(channel => channel.IsVerified).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(channel => channel.IsEnabled).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(channel => channel.VerifiedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(channel => channel.VerificationTokenHash).HasColumnType(AccountColumnTypes.Hash).UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(channel => channel.VerificationExpiresAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(channel => channel.ConsecutiveFailureCount).HasColumnType(AccountColumnTypes.SmallCounter);
        builder.Property(channel => channel.DisabledReason).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength);

        builder.HasIndex(channel => channel.UserIdentifier).HasDatabaseName("ix_notification_channels_user_identifier");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(channel => channel.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_notification_channels_user_identifier");
    }
}
