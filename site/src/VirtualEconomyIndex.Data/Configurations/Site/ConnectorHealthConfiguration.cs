using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>connector_health</c> (data model section 2.6): the last state of each marketplace connector.</summary>
internal sealed class ConnectorHealthConfiguration : IEntityTypeConfiguration<ConnectorHealth>
{
    public void Configure(EntityTypeBuilder<ConnectorHealth> builder)
    {
        builder.ToTable("connector_health");
        builder.HasKey(health => health.ConnectorName);

        builder.Property(health => health.ConnectorName).HasMaxLength(50).ValueGeneratedNever();
        builder.Property(health => health.LastAttemptAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(health => health.LastSuccessAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(health => health.LastError).HasMaxLength(500);
        builder.Property(health => health.CircuitState).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(health => health.ResumeCursor).HasMaxLength(500);
    }
}
