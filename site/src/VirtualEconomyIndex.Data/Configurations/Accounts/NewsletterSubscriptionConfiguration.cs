using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>newsletter_subscriptions</c> (data model section 2.5): double opt-in newsletter consent. The user key is
/// set to null on account deletion, so the proof of consent is kept.
/// </summary>
internal sealed class NewsletterSubscriptionConfiguration : IEntityTypeConfiguration<NewsletterSubscription>
{
    public void Configure(EntityTypeBuilder<NewsletterSubscription> builder)
    {
        builder.ToTable("newsletter_subscriptions");
        builder.HasKey(subscription => subscription.Identifier);

        builder.Property(subscription => subscription.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(subscription => subscription.Email).HasMaxLength(ApplicationUserConfiguration.IdentityTextLength).IsRequired();
        builder.Property(subscription => subscription.NormalizedEmail).HasMaxLength(ApplicationUserConfiguration.IdentityTextLength).IsRequired();
        builder.Property(subscription => subscription.ListName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(subscription => subscription.Status).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(subscription => subscription.SourceName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(subscription => subscription.ConsentTextVersion).HasMaxLength(32).IsRequired();
        builder.Property(subscription => subscription.ConfirmationTokenHash).HasColumnType(AccountColumnTypes.Hash).UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(subscription => subscription.ConfirmationSentAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(subscription => subscription.ConfirmedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(subscription => subscription.UnsubscribedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(subscription => subscription.UnsubscribeTokenHash).HasColumnType(AccountColumnTypes.Hash).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(subscription => subscription.LastClickedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(subscription => subscription.ReEngagementEmailCount)
            .HasColumnType(AccountColumnTypes.SmallCounter)
            .HasDefaultValue((byte)0)
            .ValueGeneratedNever();

        builder.HasIndex(subscription => new { subscription.NormalizedEmail, subscription.ListName })
            .IsUnique()
            .HasDatabaseName("uq_newsletter_subscriptions_normalized_email_list_name");
        builder.HasIndex(subscription => subscription.ConfirmationTokenHash)
            .IsUnique()
            .HasDatabaseName("uq_newsletter_subscriptions_confirmation_token_hash");
        builder.HasIndex(subscription => subscription.UnsubscribeTokenHash)
            .IsUnique()
            .HasDatabaseName("uq_newsletter_subscriptions_unsubscribe_token_hash");
        builder.HasIndex(subscription => subscription.UserIdentifier).HasDatabaseName("ix_newsletter_subscriptions_user_identifier");
        builder.HasIndex(subscription => new { subscription.ListName, subscription.Status }).HasDatabaseName("ix_newsletter_subscriptions_list_name_status");
        builder.HasIndex(subscription => subscription.NotificationChannelIdentifier)
            .HasDatabaseName("ix_newsletter_subscriptions_notification_channel_identifier");

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(subscription => subscription.UserIdentifier)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_newsletter_subscriptions_user_identifier");
        builder.HasOne<NotificationChannel>()
            .WithMany()
            .HasForeignKey(subscription => subscription.NotificationChannelIdentifier)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_newsletter_subscriptions_notification_channel_identifier");
    }
}
