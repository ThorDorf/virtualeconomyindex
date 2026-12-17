using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Data.Configurations.Distribution;

/// <summary>Table <c>operational_flags</c> (data model section 2.6): switches the owner sets at run time. Seeds <c>DistributionPaused</c>.</summary>
internal sealed class OperationalFlagConfiguration : IEntityTypeConfiguration<OperationalFlag>
{
    public void Configure(EntityTypeBuilder<OperationalFlag> builder)
    {
        builder.ToTable("operational_flags");
        builder.HasKey(flag => flag.FlagName);

        builder.Property(flag => flag.FlagName).HasMaxLength(64).ValueGeneratedNever();
        builder.Property(flag => flag.IsSet).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(flag => flag.UpdatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(flag => flag.UpdatedBy).HasMaxLength(64).IsRequired();

        builder.HasData(new OperationalFlag
        {
            FlagName = OperationalFlagNames.DistributionPaused,
            IsSet = false,
            UpdatedAtUtc = CatalogueColumnTypes.SeedCreatedAtUtc,
            UpdatedBy = "Migration",
        });
    }
}
