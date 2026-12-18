using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Validation;

namespace VirtualEconomyIndex.Data.Configurations.Validation;

/// <summary>
/// Table <c>validation_event_counts</c> (data model section 2.7): one counter per day, experiment, arm and event,
/// incremented with <c>INSERT ... ON DUPLICATE KEY UPDATE</c>. No foreign keys.
/// </summary>
internal sealed class ValidationEventCountConfiguration : IEntityTypeConfiguration<ValidationEventCount>
{
    public void Configure(EntityTypeBuilder<ValidationEventCount> builder)
    {
        builder.ToTable("validation_event_counts");
        builder.HasKey(count => new { count.EventDate, count.ExperimentKey, count.ArmKey, count.EventName });

        builder.Property(count => count.EventDate).HasColumnType(CatalogueColumnTypes.Date).ValueGeneratedNever();
        builder.Property(count => count.ExperimentKey).HasMaxLength(40).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(count => count.ArmKey).HasMaxLength(40).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(count => count.EventName).HasMaxLength(40).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(count => count.EventCount).IsRequired();
    }
}
