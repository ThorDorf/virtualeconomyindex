using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>entitlements</c> (data model section 2.6): the plan of a user; no row means <c>Free</c>.</summary>
internal sealed class EntitlementConfiguration : IEntityTypeConfiguration<Entitlement>
{
    public void Configure(EntityTypeBuilder<Entitlement> builder)
    {
        builder.ToTable("entitlements");
        builder.HasKey(entitlement => entitlement.UserIdentifier);

        builder.Property(entitlement => entitlement.UserIdentifier).ValueGeneratedNever();
        builder.Property(entitlement => entitlement.PlanName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(entitlement => entitlement.SourceName).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(entitlement => entitlement.ValidUntilUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(entitlement => entitlement.UpdatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(entitlement => entitlement.SubscriptionIdentifier).HasDatabaseName("ix_entitlements_subscription_identifier");

        builder.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<Entitlement>(entitlement => entitlement.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_entitlements_user_identifier");
        builder.HasOne<Subscription>()
            .WithMany()
            .HasForeignKey(entitlement => entitlement.SubscriptionIdentifier)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_entitlements_subscription_identifier");
    }
}
