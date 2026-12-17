using System.Reflection;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Domain.Tests.Indexes.Entities;

public sealed class IndexEntityShapeTests
{
    private const string EntityNamespace = "VirtualEconomyIndex.Domain.Indexes";

    private static readonly Regex IdSuffixPattern = new(@"Id(?=[A-Z]|$)", RegexOptions.CultureInvariant);

    private static readonly Type[] EntityTypeArray =
    [
        typeof(MarketIndex),
        typeof(IndexConstituent),
        typeof(IndexValue),
        typeof(MoversSnapshot),
        typeof(MarketCapitalisationSnapshot),
    ];

    private static readonly string[] IndexConstituentNavigations = ["Index"];

    private static readonly string[] MarketIndexNavigations = ["Constituents"];

    private static readonly string[] IndexStatusNames = ["Draft", "Live", "Retired"];

    private static readonly string[] IndexValueGranularityNames = ["Hourly", "Daily"];

    private static readonly string[] MoversDirectionNames = ["Gainers", "Losers"];

    private static readonly string[] CapitalisationScopeTypeNames = ["Game", "ItemClass", "Category"];

    public static TheoryData<Type> EntityTypes
    {
        get
        {
            var data = new TheoryData<Type>();
            foreach (var entityType in EntityTypeArray)
            {
                data.Add(entityType);
            }

            return data;
        }
    }

    [Fact]
    public void Every_entity_class_in_the_folder_is_listed()
    {
        var discovered = typeof(MarketIndex).Assembly.GetTypes()
            .Where(type => type.Namespace == EntityNamespace && type.IsClass && !(type.IsAbstract && type.IsSealed))
            .Select(type => type.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        var expected = EntityTypeArray.Select(entityType => entityType.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();

        Assert.Equal(expected, discovered);
    }

    [Theory]
    [MemberData(nameof(EntityTypes))]
    public void Entity_has_only_public_auto_properties_and_a_parameterless_constructor(Type entityType)
    {
        Assert.NotNull(entityType.GetConstructor(Type.EmptyTypes));

        var instanceFields = entityType
            .GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
            .Where(field => !field.Name.Contains("BackingField", StringComparison.Ordinal))
            .Select(field => field.Name)
            .ToList();
        Assert.Empty(instanceFields);

        foreach (var property in entityType.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
        {
            Assert.True(property.CanRead && property.CanWrite, $"{entityType.Name}.{property.Name} must have a public getter and setter.");
        }
    }

    [Theory]
    [MemberData(nameof(EntityTypes))]
    public void No_property_is_named_with_a_bare_Id_suffix(Type entityType)
    {
        var offending = entityType
            .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(property => IdSuffixPattern.IsMatch(property.Name))
            .Select(property => property.Name)
            .ToList();

        Assert.Empty(offending);
    }

    [Theory]
    [InlineData(typeof(MarketIndex), "Identifier", typeof(short))]
    [InlineData(typeof(MarketIndex), "CreatedAtUtc", typeof(DateTime))]
    [InlineData(typeof(MarketIndex), "Slug", typeof(string))]
    [InlineData(typeof(MarketIndex), "Name", typeof(string))]
    [InlineData(typeof(MarketIndex), "ConfigurationKey", typeof(string))]
    [InlineData(typeof(MarketIndex), "GameIdentifier", typeof(short?))]
    [InlineData(typeof(MarketIndex), "BaseValue", typeof(decimal))]
    [InlineData(typeof(MarketIndex), "BaseDate", typeof(DateOnly))]
    [InlineData(typeof(MarketIndex), "Divisor", typeof(decimal))]
    [InlineData(typeof(MarketIndex), "CurrentValue", typeof(decimal?))]
    [InlineData(typeof(MarketIndex), "PreviousCloseValue", typeof(decimal?))]
    [InlineData(typeof(MarketIndex), "CurrentValueAtUtc", typeof(DateTime?))]
    [InlineData(typeof(MarketIndex), "Status", typeof(IndexStatus))]
    [InlineData(typeof(IndexConstituent), "IndexIdentifier", typeof(short))]
    [InlineData(typeof(IndexConstituent), "EffectiveFromDate", typeof(DateOnly))]
    [InlineData(typeof(IndexConstituent), "VariantIdentifier", typeof(int))]
    [InlineData(typeof(IndexConstituent), "EffectiveToDate", typeof(DateOnly?))]
    [InlineData(typeof(IndexConstituent), "Units", typeof(decimal))]
    [InlineData(typeof(IndexConstituent), "Weight", typeof(decimal))]
    [InlineData(typeof(IndexConstituent), "Position", typeof(short))]
    [InlineData(typeof(IndexValue), "IndexIdentifier", typeof(short))]
    [InlineData(typeof(IndexValue), "Granularity", typeof(IndexValueGranularity))]
    [InlineData(typeof(IndexValue), "PeriodStartUtc", typeof(DateTime))]
    [InlineData(typeof(IndexValue), "Value", typeof(decimal))]
    [InlineData(typeof(IndexValue), "OpenValue", typeof(decimal?))]
    [InlineData(typeof(IndexValue), "HighValue", typeof(decimal?))]
    [InlineData(typeof(IndexValue), "LowValue", typeof(decimal?))]
    [InlineData(typeof(IndexValue), "CoveragePercent", typeof(decimal))]
    [InlineData(typeof(IndexValue), "ConstituentCount", typeof(short))]
    [InlineData(typeof(IndexValue), "IsFinal", typeof(bool))]
    [InlineData(typeof(MoversSnapshot), "Identifier", typeof(long))]
    [InlineData(typeof(MoversSnapshot), "CreatedAtUtc", typeof(DateTime))]
    [InlineData(typeof(MoversSnapshot), "GameIdentifier", typeof(short))]
    [InlineData(typeof(MoversSnapshot), "WindowKey", typeof(string))]
    [InlineData(typeof(MoversSnapshot), "Direction", typeof(MoversDirection))]
    [InlineData(typeof(MoversSnapshot), "Position", typeof(short))]
    [InlineData(typeof(MoversSnapshot), "VariantIdentifier", typeof(int))]
    [InlineData(typeof(MoversSnapshot), "Price", typeof(decimal))]
    [InlineData(typeof(MoversSnapshot), "PreviousPrice", typeof(decimal))]
    [InlineData(typeof(MoversSnapshot), "ChangePercent", typeof(decimal))]
    [InlineData(typeof(MoversSnapshot), "CalculatedAtUtc", typeof(DateTime))]
    [InlineData(typeof(MarketCapitalisationSnapshot), "ScopeType", typeof(CapitalisationScopeType))]
    [InlineData(typeof(MarketCapitalisationSnapshot), "ScopeIdentifier", typeof(int))]
    [InlineData(typeof(MarketCapitalisationSnapshot), "SnapshotAtUtc", typeof(DateTime))]
    [InlineData(typeof(MarketCapitalisationSnapshot), "IsDailyClose", typeof(bool))]
    [InlineData(typeof(MarketCapitalisationSnapshot), "ListedValue", typeof(decimal))]
    [InlineData(typeof(MarketCapitalisationSnapshot), "EstimatedCapitalisation", typeof(decimal?))]
    [InlineData(typeof(MarketCapitalisationSnapshot), "VariantCount", typeof(int))]
    [InlineData(typeof(MarketCapitalisationSnapshot), "PricedVariantCount", typeof(int))]
    public void Column_has_a_property_of_the_documented_type(Type entityType, string propertyName, Type expectedType)
    {
        var property = entityType.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public);

        Assert.NotNull(property);
        Assert.Equal(expectedType, property.PropertyType);
    }

    [Fact]
    public void Navigation_properties_are_only_the_documented_ones()
    {
        Assert.Equal(IndexConstituentNavigations, NavigationNames(typeof(IndexConstituent)));
        Assert.Equal(MarketIndexNavigations, NavigationNames(typeof(MarketIndex)));
        Assert.Empty(NavigationNames(typeof(IndexValue)));
        Assert.Empty(NavigationNames(typeof(MoversSnapshot)));
        Assert.Empty(NavigationNames(typeof(MarketCapitalisationSnapshot)));
    }

    [Fact]
    public void Enumerations_have_exactly_the_documented_values()
    {
        Assert.Equal(IndexStatusNames, Enum.GetNames<IndexStatus>());
        Assert.Equal(IndexValueGranularityNames, Enum.GetNames<IndexValueGranularity>());
        Assert.Equal(MoversDirectionNames, Enum.GetNames<MoversDirection>());
        Assert.Equal(CapitalisationScopeTypeNames, Enum.GetNames<CapitalisationScopeType>());
    }

    private static List<string> NavigationNames(Type entityType)
    {
        return entityType
            .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly)
            .Where(property => IsEntityClass(property.PropertyType)
                || (property.PropertyType.IsGenericType
                    && property.PropertyType.GetGenericArguments().Any(IsEntityClass)))
            .Select(property => property.Name)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToList();
    }

    private static bool IsEntityClass(Type type)
    {
        return type.Namespace == EntityNamespace && type.IsClass;
    }
}
