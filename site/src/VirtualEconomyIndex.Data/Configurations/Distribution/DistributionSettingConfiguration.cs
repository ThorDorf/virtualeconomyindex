using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Data.Configurations.Distribution;

/// <summary>Table <c>distribution_settings</c> (data model section 2.8): run-time values of the distribution jobs.</summary>
internal sealed class DistributionSettingConfiguration : IEntityTypeConfiguration<DistributionSetting>
{
    public void Configure(EntityTypeBuilder<DistributionSetting> builder)
    {
        builder.ToTable("distribution_settings");
        builder.HasKey(setting => setting.SettingName);

        builder.Property(setting => setting.SettingName).HasMaxLength(64).ValueGeneratedNever();
        builder.Property(setting => setting.Value).HasMaxLength(500).IsRequired();
        builder.Property(setting => setting.UpdatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(setting => setting.UpdatedBy).HasMaxLength(100).IsRequired();
    }
}
