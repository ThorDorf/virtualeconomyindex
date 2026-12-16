using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>ASP.NET Core Identity with <see cref="long"/> keys, with the site's naming convention and type defaults.</summary>
public sealed class IdentityProbeDbContext(DbContextOptions<IdentityProbeDbContext> options)
    : IdentityDbContext<IdentityUser<long>, IdentityRole<long>, long>(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<string>().AreUnicode();
        configurationBuilder.Properties<decimal>().HavePrecision(VirtualEconomyIndexDbContext.DefaultDecimalPrecision, VirtualEconomyIndexDbContext.DefaultDecimalScale);
        configurationBuilder.Conventions.Add(_ => new SnakeCaseNamingConvention());
    }
}
