using Microsoft.EntityFrameworkCore;

namespace VirtualEconomyIndex.Data.Context;

/// <summary>
/// The one Entity Framework Core context of the site (architecture section 2.4, data model section 0).
/// It declares no entity set: entity configurations in this assembly are found by
/// <c>ApplyConfigurationsFromAssembly</c>, and code uses <c>context.Set&lt;TEntity&gt;()</c>, so no task edits this file.
/// Tables and columns are <c>snake_case</c>, strings are Unicode and decimals are <c>decimal(18,4)</c> unless a
/// configuration says otherwise.
/// </summary>
public class VirtualEconomyIndexDbContext : DbContext
{
    public const int DefaultDecimalPrecision = 18;
    public const int DefaultDecimalScale = 4;

    public VirtualEconomyIndexDbContext(DbContextOptions<VirtualEconomyIndexDbContext> options)
        : base(options)
    {
    }

    /// <summary>For contexts derived in tests.</summary>
    protected VirtualEconomyIndexDbContext(DbContextOptions options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);

        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(VirtualEconomyIndexDbContext).Assembly);
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<string>().AreUnicode();
        configurationBuilder.Properties<decimal>().HavePrecision(DefaultDecimalPrecision, DefaultDecimalScale);
        configurationBuilder.Conventions.Add(_ => new SnakeCaseNamingConvention());
    }
}
