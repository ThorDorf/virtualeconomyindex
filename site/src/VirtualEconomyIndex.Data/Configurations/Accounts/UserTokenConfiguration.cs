using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace VirtualEconomyIndex.Data.Configurations.Accounts;

/// <summary>Table <c>user_tokens</c> (data model section 2.5): the standard Identity user token columns.</summary>
internal sealed class UserTokenConfiguration : IEntityTypeConfiguration<IdentityUserToken<long>>
{
    public void Configure(EntityTypeBuilder<IdentityUserToken<long>> builder)
    {
        builder.ToTable("user_tokens");
        builder.HasKey(token => new { token.UserId, token.LoginProvider, token.Name });

        builder.Property(token => token.UserId).HasColumnName("user_identifier");
        builder.Property(token => token.LoginProvider).HasMaxLength(ApplicationUserLoginConfiguration.LoginProviderLength);
        builder.Property(token => token.Name).HasMaxLength(ApplicationUserLoginConfiguration.ProviderKeyLength);
    }
}
