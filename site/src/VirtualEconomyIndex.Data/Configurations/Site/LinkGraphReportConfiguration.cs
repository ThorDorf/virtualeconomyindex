using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>link_graph_reports</c> (data model section 2.4): the nightly orphan report, kept forever.</summary>
internal sealed class LinkGraphReportConfiguration : IEntityTypeConfiguration<LinkGraphReport>
{
    public void Configure(EntityTypeBuilder<LinkGraphReport> builder)
    {
        builder.ToTable("link_graph_reports");
        builder.HasKey(report => report.ReportDate);

        builder.Property(report => report.ReportDate).HasColumnType(CatalogueColumnTypes.Date).ValueGeneratedNever();
        builder.Property(report => report.PassesCheck).HasColumnType(CatalogueColumnTypes.Boolean);
        builder.Property(report => report.CalculatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
    }
}
