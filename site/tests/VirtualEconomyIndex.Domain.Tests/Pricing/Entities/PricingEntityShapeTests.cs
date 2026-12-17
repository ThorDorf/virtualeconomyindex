using System.Reflection;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Domain.Tests.Pricing.Entities;

/// <summary>
/// Shape checks for the marketplaces and prices entities (DAT-005), using the same reflection rules as
/// the catalogue entities (DAT-004): auto-properties only, a public parameterless constructor, and no
/// property named like an identifier suffix (guards against <c>ItemId</c>).
/// </summary>
public sealed class PricingEntityShapeTests
{
    private const string PricingNamespace = "VirtualEconomyIndex.Domain.Pricing";

    private static readonly Regex IdentifierSuffixPattern = new("Id(?:[A-Z]|$)", RegexOptions.CultureInvariant);

    [Fact]
    public void The_folder_contains_ten_entity_classes()
    {
        var classNames = PricingTypes().Where(type => type.IsClass).Select(type => type.Name).Order(StringComparer.Ordinal).ToList();

        Assert.Equal(
            [
                "Currency",
                "ExchangeRate",
                "Marketplace",
                "MarketplaceListingSummary",
                "PriceObservation",
                "PriceRollupDaily",
                "PriceRollupHourly",
                "ReferencePrice",
                "ReferencePriceDaily",
                "ReferencePriceHourly",
            ],
            classNames);
    }

    [Fact]
    public void The_folder_contains_three_enumerations()
    {
        var enumerationNames = PricingTypes().Where(type => type.IsEnum).Select(type => type.Name).Order(StringComparer.Ordinal).ToList();

        Assert.Equal(["CurrencyType", "MarketplaceType", "PermissionStatus"], enumerationNames);
    }

    [Fact]
    public void Every_entity_class_has_only_auto_properties_and_a_public_parameterless_constructor()
    {
        var violations = new List<string>();

        foreach (var type in PricingTypes().Where(type => type.IsClass))
        {
            var publicConstructors = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance);
            if (publicConstructors.Length != 1 || publicConstructors[0].GetParameters().Length != 0)
            {
                violations.Add($"{type.Name} must have exactly one public parameterless constructor.");
            }

            foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (!field.Name.EndsWith(">k__BackingField", StringComparison.Ordinal))
                {
                    violations.Add($"{type.Name}.{field.Name} is a field; only auto-properties are allowed.");
                }
            }

            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                if (!method.IsSpecialName)
                {
                    violations.Add($"{type.Name}.{method.Name} is a method; entities have no behaviour.");
                }
            }

            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                if (property.GetMethod?.IsPublic != true || property.SetMethod?.IsPublic != true)
                {
                    violations.Add($"{type.Name}.{property.Name} must have a public getter and a public setter.");
                }

                if (IdentifierSuffixPattern.IsMatch(property.Name))
                {
                    violations.Add($"{type.Name}.{property.Name} looks like a foreign key named with 'Id'; use 'Identifier' instead.");
                }
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Entities_without_an_identifier_have_no_property_named_Identifier_or_CreatedAtUtc()
    {
        string[] entitiesWithoutIdentifier =
        [
            "PriceObservation",
            "PriceRollupHourly",
            "PriceRollupDaily",
            "MarketplaceListingSummary",
            "ReferencePrice",
            "ReferencePriceHourly",
            "ReferencePriceDaily",
            "ExchangeRate",
        ];

        var violations = new List<string>();
        foreach (var name in entitiesWithoutIdentifier)
        {
            var type = PricingTypes().Single(candidate => candidate.IsClass && candidate.Name == name);
            foreach (var forbidden in new[] { "Identifier", "CreatedAtUtc" })
            {
                if (type.GetProperty(forbidden) is not null)
                {
                    violations.Add($"{name} must not have a {forbidden} property (its primary key is composite or natural).");
                }
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Entities_with_an_identifier_have_Identifier_and_CreatedAtUtc()
    {
        string[] entitiesWithIdentifier = ["Marketplace", "Currency"];

        var violations = new List<string>();
        foreach (var name in entitiesWithIdentifier)
        {
            var type = PricingTypes().Single(candidate => candidate.IsClass && candidate.Name == name);
            if (type.GetProperty("Identifier") is null || type.GetProperty("CreatedAtUtc") is null)
            {
                violations.Add($"{name} must have Identifier and CreatedAtUtc properties.");
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void High_volume_price_entities_have_no_navigation_properties()
    {
        string[] highVolumeEntities =
        [
            "PriceObservation",
            "PriceRollupHourly",
            "PriceRollupDaily",
            "ReferencePriceHourly",
        ];

        var violations = new List<string>();
        foreach (var name in highVolumeEntities)
        {
            var type = PricingTypes().Single(candidate => candidate.IsClass && candidate.Name == name);
            foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                var isNavigation = property.PropertyType.Namespace == PricingNamespace && property.PropertyType.IsClass;
                if (isNavigation)
                {
                    violations.Add($"{name}.{property.Name} is a navigation property; high-volume entities have none.");
                }
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    // The namespace also holds value objects and calculators (workstream convention 1), so only the entity
    // and enumeration names of this task are checked.
    private static readonly string[] EntityAndEnumerationNames =
    [
        "Currency",
        "ExchangeRate",
        "Marketplace",
        "MarketplaceListingSummary",
        "PriceObservation",
        "PriceRollupDaily",
        "PriceRollupHourly",
        "ReferencePrice",
        "ReferencePriceDaily",
        "ReferencePriceHourly",
        "CurrencyType",
        "MarketplaceType",
        "PermissionStatus",
    ];

    private static IEnumerable<Type> PricingTypes()
    {
        return typeof(VirtualEconomyIndex.Domain.AssemblyMarker).Assembly.GetTypes()
            .Where(type => type.Namespace == PricingNamespace && type.IsPublic && EntityAndEnumerationNames.Contains(type.Name, StringComparer.Ordinal));
    }
}
