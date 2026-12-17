using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>user_claims</c> (data model section 2.5): the standard Identity user claim columns.</summary>
internal sealed class UserClaimConfiguration : IEntityTypeConfiguration<IdentityUserClaim<long>>
{
    public void Configure(EntityTypeBuilder<IdentityUserClaim<long>> builder)
    {
        builder.ToTable("user_claims");
        builder.HasKey(claim => claim.Id);

        builder.Property(claim => claim.Id).HasColumnName("identifier");
        builder.Property(claim => claim.UserId).HasColumnName("user_identifier");

        builder.HasIndex(claim => claim.UserId).HasDatabaseName("ix_user_claims_user_identifier");
    }
}
