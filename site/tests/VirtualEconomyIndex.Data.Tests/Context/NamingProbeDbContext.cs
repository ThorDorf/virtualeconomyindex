using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.Context;

/// <summary>The site's context with two probe entities; it inherits the naming convention and the type defaults.</summary>
public sealed class NamingProbeDbContext(DbContextOptions<NamingProbeDbContext> options) : VirtualEconomyIndexDbContext(options)
{
    public const string ExplicitTableName = "ExplicitTable";
    public const string ExplicitColumnName = "ExplicitColumn";

    public static NamingProbeDbContext CreateWithoutDatabase()
    {
        var options = new DbContextOptionsBuilder<NamingProbeDbContext>()
            .UseMySQL("Server=localhost;Port=3307;Database=naming_probe;User ID=naming_probe;Password=naming_probe")
            .Options;
        return new NamingProbeDbContext(options);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<NamingProbeEntity>(entity =>
        {
            entity.HasKey(probe => probe.Identifier);
            entity.Property(probe => probe.MarketHashName).HasMaxLength(200);
            entity.Property(probe => probe.ExplicitlyNamedColumn).HasMaxLength(20).HasColumnName(ExplicitColumnName);
        });

        modelBuilder.Entity<ExplicitlyNamedProbeEntity>(entity =>
        {
            entity.ToTable(ExplicitTableName);
            entity.HasKey(probe => probe.Identifier);
            entity.Property(probe => probe.ConfiguredPrecisionAmount).HasPrecision(20, 2);
        });
    }
}
