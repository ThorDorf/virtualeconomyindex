using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Configurations.Catalogue;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>
/// Table <c>account_deletions</c> (data model section 2.6): the account deletion log. It holds identifiers only, so
/// <c>user_identifier</c> has no foreign key.
/// </summary>
internal sealed class AccountDeletionConfiguration : IEntityTypeConfiguration<AccountDeletion>
{
    public void Configure(EntityTypeBuilder<AccountDeletion> builder)
    {
        builder.ToTable("account_deletions");
        builder.HasKey(deletion => deletion.Identifier);

        builder.Property(deletion => deletion.CreatedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(deletion => deletion.DeletedAtUtc).HasColumnType(CatalogueColumnTypes.DateTime);
        builder.Property(deletion => deletion.Reason).HasConversion<string>().HasMaxLength(CatalogueColumnTypes.EnumerationLength).IsRequired();

        builder.HasIndex(deletion => deletion.UserIdentifier).HasDatabaseName("ix_account_deletions_user_identifier");
        builder.HasIndex(deletion => deletion.DeletedAtUtc).HasDatabaseName("ix_account_deletions_deleted_at_utc");
    }
}
