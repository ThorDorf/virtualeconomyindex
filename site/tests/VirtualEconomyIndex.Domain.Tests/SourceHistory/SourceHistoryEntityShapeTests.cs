using System.Reflection;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Domain.Tests.SourceHistory;

/// <summary>Shape checks of the source history entities and enumerations (task DAT-088 step 1); types are listed by name.</summary>
public sealed class SourceHistoryEntityShapeTests
{
    private static readonly Type[] Entities = [typeof(SourcePriceDaily), typeof(SourceSalesStatistic)];

    [Fact]
    public void Every_entity_has_only_auto_properties_and_a_public_parameterless_constructor()
    {
        foreach (var entity in Entities)
        {
            Assert.True(entity.GetConstructor(Type.EmptyTypes) is { IsPublic: true }, $"{entity.Name} needs a public parameterless constructor.");

            var behaviour = entity
                .GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(method => !method.IsSpecialName)
                .ToList();
            Assert.Empty(behaviour);

            foreach (var property in entity.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                Assert.True(property.GetMethod is { IsPublic: true } && property.SetMethod is { IsPublic: true }, $"{entity.Name}.{property.Name} must be read-write and public.");
            }
        }
    }

    [Fact]
    public void Source_price_daily_has_the_documented_properties()
    {
        AssertProperties(
            typeof(SourcePriceDaily),
            ("VariantIdentifier", typeof(int)),
            ("SourceName", typeof(string)),
            ("PriceDate", typeof(DateOnly)),
            ("PriceKind", typeof(SourcePriceKind)),
            ("PriceAmount", typeof(decimal)),
            ("CurrencyCode", typeof(string)),
            ("Volume", typeof(int?)),
            ("ImportedAtUtc", typeof(DateTime)));
    }

    [Fact]
    public void Source_sales_statistic_has_the_documented_properties()
    {
        AssertProperties(
            typeof(SourceSalesStatistic),
            ("VariantIdentifier", typeof(int)),
            ("SourceName", typeof(string)),
            ("WindowDays", typeof(short)),
            ("MinimumPrice", typeof(decimal?)),
            ("MaximumPrice", typeof(decimal?)),
            ("AveragePrice", typeof(decimal?)),
            ("MedianPrice", typeof(decimal?)),
            ("Volume", typeof(int)),
            ("CurrencyCode", typeof(string)),
            ("ObservedAtUtc", typeof(DateTime)));
    }

    [Fact]
    public void Enumerations_have_the_documented_names_in_order()
    {
        Assert.Equal("MedianSale,AverageSale,LowestAsk,GuidePrice", string.Join(",", Enum.GetNames<SourcePriceKind>()));
        Assert.Equal("Archive,Backcast", string.Join(",", Enum.GetNames<HistoryBasis>()));
    }

    [Fact]
    public void Reference_price_daily_has_a_history_basis_property()
    {
        Assert.Equal(typeof(HistoryBasis), typeof(ReferencePriceDaily).GetProperty("HistoryBasis")?.PropertyType);
        Assert.Equal(HistoryBasis.Archive, new ReferencePriceDaily().HistoryBasis);
    }

    private static void AssertProperties(Type entity, params (string Name, Type PropertyType)[] expected)
    {
        var actual = entity.GetProperties().Select(property => (property.Name, property.PropertyType)).OrderBy(pair => pair.Name, StringComparer.Ordinal);
        Assert.Equal(expected.OrderBy(pair => pair.Name, StringComparer.Ordinal), actual);
    }
}
