using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;

namespace VirtualEconomyIndex.Data.Configurations.Distribution;

/// <summary>Table <c>newsletter_issues</c> (data model section 2.8). <c>last_sent_subscription_identifier</c> has no foreign key.</summary>
internal sealed class NewsletterIssueConfiguration : IEntityTypeConfiguration<NewsletterIssue>
{
    public void Configure(EntityTypeBuilder<NewsletterIssue> builder)
    {
        builder.ToTable("newsletter_issues");
        builder.HasKey(issue => issue.Identifier);

        // The database driver hands a date column out as a DateTime only.
        builder.Property(issue => issue.IssueDate)
            .HasColumnType(CatalogueColumnTypes.Date)
            .HasConversion(date => date.ToDateTime(TimeOnly.MinValue), value => DateOnly.FromDateTime(value));
        builder.Property(issue => issue.Edition).HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(issue => issue.Subject).HasMaxLength(200).IsRequired();
        builder.Property(issue => issue.BodyHtml).HasColumnType("mediumtext").IsRequired();
        builder.Property(issue => issue.BodyText).HasColumnType("mediumtext").IsRequired();
        builder.Property(issue => issue.State).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();
        builder.Property(issue => issue.SentAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(issue => issue.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);

        builder.HasIndex(issue => new { issue.IssueDate, issue.Edition })
            .IsUnique()
            .HasDatabaseName("uq_newsletter_issues_issue_date_edition");
    }
}
