using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>role_claims</c> (data model section 2.5): the standard Identity role claim columns.</summary>
internal sealed class RoleClaimConfiguration : IEntityTypeConfiguration<IdentityRoleClaim<long>>
{
    public void Configure(EntityTypeBuilder<IdentityRoleClaim<long>> builder)
    {
        builder.ToTable("role_claims");
        builder.HasKey(claim => claim.Id);

        builder.Property(claim => claim.Id).HasColumnName("identifier");
        builder.Property(claim => claim.RoleId).HasColumnName("role_identifier");

        builder.HasIndex(claim => claim.RoleId).HasDatabaseName("ix_role_claims_role_identifier");
    }
}
