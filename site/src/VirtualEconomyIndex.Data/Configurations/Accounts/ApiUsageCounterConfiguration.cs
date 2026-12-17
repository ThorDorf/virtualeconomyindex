using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>api_usage_counters</c> (data model section 2.6): requests per key and day. The counters belong to the key
/// and cascade with it (and so with the user).
/// </summary>
internal sealed class ApiUsageCounterConfiguration : IEntityTypeConfiguration<ApiUsageCounter>
{
    public void Configure(EntityTypeBuilder<ApiUsageCounter> builder)
    {
        builder.ToTable("api_usage_counters");
        builder.HasKey(counter => new { counter.ApiKeyIdentifier, counter.UsageDate });

        builder.Property(counter => counter.ApiKeyIdentifier).ValueGeneratedNever();
        builder.Property(counter => counter.UsageDate).HasColumnType(CatalogueColumnTypes.Date).ValueGeneratedNever();

        builder.HasOne<ApiKey>()
            .WithMany()
            .HasForeignKey(counter => counter.ApiKeyIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_api_usage_counters_api_key_identifier");
    }
}
