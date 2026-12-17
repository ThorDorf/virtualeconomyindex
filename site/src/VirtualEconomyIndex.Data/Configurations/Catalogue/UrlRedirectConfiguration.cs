using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Configurations.Catalogue;

/// <summary>Table <c>url_redirects</c> (data model section 2.4): 301 to <c>to_path</c>, or 410 with a null target (URL-5).</summary>
internal sealed class UrlRedirectConfiguration : IEntityTypeConfiguration<UrlRedirect>
{
    public void Configure(EntityTypeBuilder<UrlRedirect> builder)
    {
        builder.ToTable("url_redirects");
        builder.HasKey(redirect => redirect.Identifier);

        builder.Property(redirect => redirect.FromPath).HasMaxLength(255).IsRequired().UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(redirect => redirect.ToPath).HasMaxLength(255).UseCollation(CatalogueColumnTypes.BinaryCollation);
        builder.Property(redirect => redirect.Reason).HasMaxLength(200).IsRequired();
        builder.Property(redirect => redirect.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(redirect => redirect.FromPath).IsUnique().HasDatabaseName("uq_url_redirects_from_path");
    }
}
