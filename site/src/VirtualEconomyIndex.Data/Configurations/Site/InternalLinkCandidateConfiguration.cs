using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Site;

/// <summary>Table <c>internal_link_candidates</c> (DAT-090): the links a link graph run has found so far, published to <c>internal_links</c> in the run's final step. Temporary rows, so no foreign keys.</summary>
internal sealed class InternalLinkCandidateConfiguration : IEntityTypeConfiguration<InternalLinkCandidate>
{
    public void Configure(EntityTypeBuilder<InternalLinkCandidate> builder)
    {
        builder.ToTable("internal_link_candidates");
        builder.HasKey(link => new { link.JobRunIdentifier, link.SourcePageIdentifier, link.TargetUrlPath });

        builder.Property(link => link.JobRunIdentifier).ValueGeneratedNever();
        builder.Property(link => link.SourcePageIdentifier).ValueGeneratedNever();
        builder.Property(link => link.TargetUrlPath).HasMaxLength(255).UseCollation(CatalogueColumnTypes.BinaryCollation).ValueGeneratedNever();
        builder.Property(link => link.TargetStatus).HasConversion<string>().HasMaxLength(16).IsRequired();
    }
}
