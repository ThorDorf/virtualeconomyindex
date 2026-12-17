using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>container_valuation_daily</c> (data model section 2.1).</summary>
internal sealed class ContainerValuationDailyConfiguration : IEntityTypeConfiguration<ContainerValuationDaily>
{
    public void Configure(EntityTypeBuilder<ContainerValuationDaily> builder)
    {
        builder.ToTable("container_valuation_daily");
        builder.HasKey(valuation => new { valuation.ContainerIdentifier, valuation.ValuationDate });

        builder.Property(valuation => valuation.ValuationDate).HasColumnType(CatalogueColumnTypes.Date);
        builder.Property(valuation => valuation.ExpectedValue).HasPrecision(18, 4);
        builder.Property(valuation => valuation.OpeningCost).HasPrecision(18, 4);
        builder.Property(valuation => valuation.ReturnRatio).HasPrecision(8, 4);
        builder.Property(valuation => valuation.PricedContentShare).HasPrecision(5, 4);
        builder.Property(valuation => valuation.CalculatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasOne<Container>()
            .WithMany()
            .HasForeignKey(valuation => valuation.ContainerIdentifier)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_container_valuation_daily_container_identifier");
    }
}
