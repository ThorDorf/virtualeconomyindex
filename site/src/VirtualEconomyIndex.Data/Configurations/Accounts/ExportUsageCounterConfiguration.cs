using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Data.Identity;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>export_usage_counters</c> (data model section 2.6): exports per user and day.</summary>
internal sealed class ExportUsageCounterConfiguration : IEntityTypeConfiguration<ExportUsageCounter>
{
    public void Configure(EntityTypeBuilder<ExportUsageCounter> builder)
    {
        builder.ToTable("export_usage_counters");
        builder.HasKey(counter => new { counter.UserIdentifier, counter.UsageDate });

        builder.Property(counter => counter.UserIdentifier).ValueGeneratedNever();
        builder.Property(counter => counter.UsageDate).HasColumnType(CatalogueColumnTypes.Date).ValueGeneratedNever();

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(counter => counter.UserIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_export_usage_counters_user_identifier");
    }
}
