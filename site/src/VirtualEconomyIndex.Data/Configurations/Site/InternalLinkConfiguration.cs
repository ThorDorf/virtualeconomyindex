using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>internal_links</c> (data model section 2.4): the internal link graph of the last nightly crawl.</summary>
internal sealed class InternalLinkConfiguration : IEntityTypeConfiguration<InternalLink>
{
    public void Configure(EntityTypeBuilder<InternalLink> builder)
    {
        builder.ToTable("internal_links");
        builder.HasKey(link => new { link.SourcePageIdentifier, link.TargetUrlPath });

        builder.Property(link => link.SourcePageIdentifier).ValueGeneratedNever();
        builder.Property(link => link.TargetUrlPath).HasMaxLength(255).UseCollation(CatalogueColumnTypes.BinaryCollation).ValueGeneratedNever();
        builder.Property(link => link.TargetStatus).HasConversion<string>().HasMaxLength(16).IsRequired();

        builder.HasIndex(link => link.TargetPageIdentifier).HasDatabaseName("ix_internal_links_target_page_identifier");

        builder.HasOne<PageIndexState>()
            .WithMany()
            .HasForeignKey(link => link.SourcePageIdentifier)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_internal_links_source_page_identifier");
        builder.HasOne<PageIndexState>()
            .WithMany()
            .HasForeignKey(link => link.TargetPageIdentifier)
            .OnDelete(DeleteBehavior.SetNull)
            .HasConstraintName("fk_internal_links_target_page_identifier");
    }
}
