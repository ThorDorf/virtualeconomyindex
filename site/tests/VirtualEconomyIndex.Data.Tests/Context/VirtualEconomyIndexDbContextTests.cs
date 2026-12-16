using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Tests.Context;

public sealed class VirtualEconomyIndexDbContextTests
{
    [Fact]
    public void The_context_declares_no_entity_set()
    {
        var entitySetProperties = typeof(VirtualEconomyIndexDbContext)
            .GetProperties()
            .Where(property => property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>));

        Assert.Empty(entitySetProperties);
    }

    [Fact]
    public void Table_and_column_names_are_snake_case()
    {
        using var context = NamingProbeDbContext.CreateWithoutDatabase();
        var entityType = context.Model.FindEntityType(typeof(NamingProbeEntity))!;

        Assert.Equal("naming_probe_entity", entityType.GetTableName());
        Assert.Equal("identifier", ColumnName(entityType, nameof(NamingProbeEntity.Identifier)));
        Assert.Equal("market_hash_name", ColumnName(entityType, nameof(NamingProbeEntity.MarketHashName)));
        Assert.Equal("sales_count_last_24_hours", ColumnName(entityType, nameof(NamingProbeEntity.SalesCountLast24Hours)));
        Assert.Equal("observed_at_utc", ColumnName(entityType, nameof(NamingProbeEntity.ObservedAtUtc)));
    }

    [Fact]
    public void Explicit_names_win()
    {
        using var context = NamingProbeDbContext.CreateWithoutDatabase();

        var explicitTable = context.Model.FindEntityType(typeof(ExplicitlyNamedProbeEntity))!;
        var namingProbe = context.Model.FindEntityType(typeof(NamingProbeEntity))!;

        Assert.Equal(NamingProbeDbContext.ExplicitTableName, explicitTable.GetTableName());
        Assert.Equal(NamingProbeDbContext.ExplicitColumnName, ColumnName(namingProbe, nameof(NamingProbeEntity.ExplicitlyNamedColumn)));
    }

    [Fact]
    public void Decimals_default_to_precision_18_and_scale_4_and_explicit_precision_wins()
    {
        using var context = NamingProbeDbContext.CreateWithoutDatabase();
        var namingProbe = context.Model.FindEntityType(typeof(NamingProbeEntity))!;
        var explicitTable = context.Model.FindEntityType(typeof(ExplicitlyNamedProbeEntity))!;

        foreach (var propertyName in new[] { nameof(NamingProbeEntity.LowestPrice), nameof(NamingProbeEntity.HighestBuyOrderPrice) })
        {
            var property = namingProbe.FindProperty(propertyName)!;
            Assert.Equal(18, property.GetPrecision());
            Assert.Equal(4, property.GetScale());
        }

        var configured = explicitTable.FindProperty(nameof(ExplicitlyNamedProbeEntity.ConfiguredPrecisionAmount))!;
        Assert.Equal(20, configured.GetPrecision());
        Assert.Equal(2, configured.GetScale());
    }

    [Fact]
    public void Strings_are_unicode()
    {
        using var context = NamingProbeDbContext.CreateWithoutDatabase();
        var property = context.Model.FindEntityType(typeof(NamingProbeEntity))!.FindProperty(nameof(NamingProbeEntity.MarketHashName))!;

        Assert.True(property.IsUnicode());
    }

    private static string? ColumnName(IEntityType entityType, string propertyName)
    {
        var property = entityType.FindProperty(propertyName)!;
        return property.GetColumnName(StoreObjectIdentifier.Table(entityType.GetTableName()!, entityType.GetSchema()));
    }
}
