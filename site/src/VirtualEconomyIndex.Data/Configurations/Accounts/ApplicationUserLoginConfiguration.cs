using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using VirtualEconomyIndex.Data.Identity;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>user_external_logins</c> (data model section 2.5): Steam and Google sign-ins of a user.</summary>
internal sealed class ApplicationUserLoginConfiguration : IEntityTypeConfiguration<ApplicationUserLogin>
{
    /// <summary>Length of <c>login_provider</c> (<c>Steam</c>, <c>Google</c>).</summary>
    public const int LoginProviderLength = 64;

    /// <summary>Length of <c>provider_key</c> (Steam identifier or Google subject).</summary>
    public const int ProviderKeyLength = 128;

    public void Configure(EntityTypeBuilder<ApplicationUserLogin> builder)
    {
        builder.ToTable("user_external_logins");
        builder.HasKey(login => new { login.LoginProvider, login.ProviderKey });

        builder.Property(login => login.LoginProvider).HasMaxLength(LoginProviderLength);
        builder.Property(login => login.ProviderKey).HasMaxLength(ProviderKeyLength);
        builder.Property(login => login.ProviderDisplayName).HasMaxLength(100);
        builder.Property(login => login.ProviderAvatarUrl).HasMaxLength(500);
        builder.Property(login => login.UserId).HasColumnName("user_identifier");

        builder.HasIndex(login => login.UserId).HasDatabaseName("ix_user_external_logins_user_identifier");
    }
}
