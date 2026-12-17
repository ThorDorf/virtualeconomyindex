using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.ProviderVerification;

/// <summary>The site's context with one probe entity, created with <c>EnsureCreated</c> for verification (c).</summary>
public sealed class NamingVerificationDbContext(DbContextOptions<NamingVerificationDbContext> options) : VirtualEconomyIndexDbContext(options)
{
    public const string ExplicitTableName = "naming_probes";
    public const string ExplicitColumnName = "ExplicitColumn";

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<NamingProbeRecord>(entity =>
        {
            entity.ToTable(ExplicitTableName);
            entity.HasKey(record => record.Identifier);
            entity.Property(record => record.MarketHashName).HasMaxLength(200);
            entity.Property(record => record.ExplicitlyNamed).HasMaxLength(20).HasColumnName(ExplicitColumnName);
            entity.Property(record => record.ObservedAtUtc).HasColumnType("datetime(0)");
        });
    }
}
