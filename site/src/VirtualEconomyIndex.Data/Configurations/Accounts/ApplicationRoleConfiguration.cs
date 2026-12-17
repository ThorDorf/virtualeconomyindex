using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Identity;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>roles</c> (data model section 2.5): the standard Identity role columns, <see cref="long"/> keys.</summary>
internal sealed class ApplicationRoleConfiguration : IEntityTypeConfiguration<ApplicationRole>
{
    public void Configure(EntityTypeBuilder<ApplicationRole> builder)
    {
        builder.ToTable("roles");
        builder.HasKey(role => role.Id);

        builder.Property(role => role.Id).HasColumnName("identifier");
        builder.Property(role => role.Name).HasMaxLength(ApplicationUserConfiguration.IdentityTextLength);
        builder.Property(role => role.NormalizedName).HasMaxLength(ApplicationUserConfiguration.IdentityTextLength);
        builder.Property(role => role.ConcurrencyStamp).HasMaxLength(ApplicationUserConfiguration.StampLength).IsConcurrencyToken();

        builder.HasIndex(role => role.NormalizedName).IsUnique().HasDatabaseName("uq_roles_normalized_name");

        builder.HasMany<IdentityUserRole<long>>()
            .WithOne()
            .HasForeignKey(userRole => userRole.RoleId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_user_roles_role_identifier");
        builder.HasMany<IdentityRoleClaim<long>>()
            .WithOne()
            .HasForeignKey(claim => claim.RoleId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_role_claims_role_identifier");
    }
}
