using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>user_roles</c> (data model section 2.5): the standard Identity user-to-role columns.</summary>
internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<IdentityUserRole<long>>
{
    public void Configure(EntityTypeBuilder<IdentityUserRole<long>> builder)
    {
        builder.ToTable("user_roles");
        builder.HasKey(userRole => new { userRole.UserId, userRole.RoleId });

        builder.Property(userRole => userRole.UserId).HasColumnName("user_identifier");
        builder.Property(userRole => userRole.RoleId).HasColumnName("role_identifier");

        builder.HasIndex(userRole => userRole.RoleId).HasDatabaseName("ix_user_roles_role_identifier");
    }
}
