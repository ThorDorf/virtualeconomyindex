using System.Reflection;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue.Entities;

/// <summary>
/// Checks every column of docs/07-data-model.md section 2.1 against its entity property:
/// the type (after the SQL to C# mapping) and whether the column is nullable.
/// Columns the data model does not mark as null are not nullable.
/// </summary>
public sealed class CatalogueEntityColumnTests
{
    private static readonly (Type Entity, string Property, Type Type, bool IsNullable)[] ExpectedColumns =
    [
        // games
        (typeof(Game), "Identifier", typeof(short), false),
        (typeof(Game), "Slug", typeof(string), false),
        (typeof(Game), "Name", typeof(string), false),
        (typeof(Game), "ShortName", typeof(string), false),
        (typeof(Game), "SourceGameKey", typeof(string), true),
        (typeof(Game), "EconomyType", typeof(EconomyType), false),
        (typeof(Game), "NativeCurrencyIdentifier", typeof(short), true),
        (typeof(Game), "IsReleased", typeof(bool), false),
        (typeof(Game), "SortOrder", typeof(short), false),
        (typeof(Game), "AttributesJson", typeof(string), true),
        (typeof(Game), "CreatedAtUtc", typeof(DateTime), false),

        // item_classes
        (typeof(ItemClass), "Identifier", typeof(short), false),
        (typeof(ItemClass), "GameIdentifier", typeof(short), false),
        (typeof(ItemClass), "ClassKey", typeof(string), false),
        (typeof(ItemClass), "Name", typeof(string), false),
        (typeof(ItemClass), "PluralName", typeof(string), false),
        (typeof(ItemClass), "TemplateName", typeof(ItemClassTemplate), false),
        (typeof(ItemClass), "SortOrder", typeof(short), false),
        (typeof(ItemClass), "CreatedAtUtc", typeof(DateTime), false),

        // item_categories
        (typeof(ItemCategory), "Identifier", typeof(int), false),
        (typeof(ItemCategory), "GameIdentifier", typeof(short), false),
        (typeof(ItemCategory), "ParentCategoryIdentifier", typeof(int), true),
        (typeof(ItemCategory), "ItemClassIdentifier", typeof(short), true),
        (typeof(ItemCategory), "Path", typeof(string), false),
        (typeof(ItemCategory), "Slug", typeof(string), false),
        (typeof(ItemCategory), "Name", typeof(string), false),
        (typeof(ItemCategory), "ItemCount", typeof(int), false),
        (typeof(ItemCategory), "SortOrder", typeof(short), false),
        (typeof(ItemCategory), "CreatedAtUtc", typeof(DateTime), false),

        // rarities
        (typeof(Rarity), "Identifier", typeof(short), false),
        (typeof(Rarity), "GameIdentifier", typeof(short), false),
        (typeof(Rarity), "RarityKey", typeof(string), false),
        (typeof(Rarity), "Name", typeof(string), false),
        (typeof(Rarity), "ColourHex", typeof(string), false),
        (typeof(Rarity), "SortOrder", typeof(short), false),
        (typeof(Rarity), "CreatedAtUtc", typeof(DateTime), false),

        // items
        (typeof(Item), "Identifier", typeof(int), false),
        (typeof(Item), "GameIdentifier", typeof(short), false),
        (typeof(Item), "ItemClassIdentifier", typeof(short), false),
        (typeof(Item), "CategoryIdentifier", typeof(int), true),
        (typeof(Item), "RarityIdentifier", typeof(short), true),
        (typeof(Item), "SourceKey", typeof(string), false),
        (typeof(Item), "Name", typeof(string), false),
        (typeof(Item), "Slug", typeof(string), false),
        (typeof(Item), "Description", typeof(string), true),
        (typeof(Item), "ImageSourceUrl", typeof(string), true),
        (typeof(Item), "ImageFileName", typeof(string), true),
        (typeof(Item), "ReleasedOn", typeof(DateOnly), true),
        (typeof(Item), "Status", typeof(ItemStatus), false),
        (typeof(Item), "DefaultVariantIdentifier", typeof(int), true),
        (typeof(Item), "AttributesJson", typeof(string), true),
        (typeof(Item), "UpdatedAtUtc", typeof(DateTime), false),
        (typeof(Item), "CreatedAtUtc", typeof(DateTime), false),

        // item_variants
        (typeof(ItemVariant), "Identifier", typeof(int), false),
        (typeof(ItemVariant), "ItemIdentifier", typeof(int), false),
        (typeof(ItemVariant), "GameIdentifier", typeof(short), false),
        (typeof(ItemVariant), "MarketHashName", typeof(string), true),
        (typeof(ItemVariant), "Slug", typeof(string), false),
        (typeof(ItemVariant), "Label", typeof(string), false),
        (typeof(ItemVariant), "SortOrder", typeof(short), false),
        (typeof(ItemVariant), "EstimatedSupply", typeof(long), true),
        (typeof(ItemVariant), "SupplySource", typeof(string), true),
        (typeof(ItemVariant), "Status", typeof(ItemStatus), false),
        (typeof(ItemVariant), "AttributesJson", typeof(string), true),
        (typeof(ItemVariant), "CreatedAtUtc", typeof(DateTime), false),

        // marketplace_variant_mappings
        (typeof(MarketplaceVariantMapping), "MarketplaceIdentifier", typeof(short), false),
        (typeof(MarketplaceVariantMapping), "ExternalItemIdentifier", typeof(string), false),
        (typeof(MarketplaceVariantMapping), "VariantIdentifier", typeof(int), false),

        // containers
        (typeof(Container), "Identifier", typeof(int), false),
        (typeof(Container), "ItemIdentifier", typeof(int), false),
        (typeof(Container), "ContainerType", typeof(ContainerType), false),
        (typeof(Container), "KeyItemIdentifier", typeof(int), true),
        (typeof(Container), "AttributesJson", typeof(string), true),
        (typeof(Container), "CreatedAtUtc", typeof(DateTime), false),

        // container_contents
        (typeof(ContainerContent), "ContainerIdentifier", typeof(int), false),
        (typeof(ContainerContent), "ItemIdentifier", typeof(int), false),
        (typeof(ContainerContent), "RarityIdentifier", typeof(short), true),
        (typeof(ContainerContent), "IsSpecialItem", typeof(bool), false),
        (typeof(ContainerContent), "DropProbability", typeof(decimal), true),

        // container_rarity_odds
        (typeof(ContainerRarityOdds), "ContainerIdentifier", typeof(int), false),
        (typeof(ContainerRarityOdds), "RarityIdentifier", typeof(short), false),
        (typeof(ContainerRarityOdds), "Probability", typeof(decimal), false),
        (typeof(ContainerRarityOdds), "SourceUrl", typeof(string), false),

        // container_valuation_daily
        (typeof(ContainerValuationDaily), "ContainerIdentifier", typeof(int), false),
        (typeof(ContainerValuationDaily), "ValuationDate", typeof(DateOnly), false),
        (typeof(ContainerValuationDaily), "ExpectedValue", typeof(decimal), false),
        (typeof(ContainerValuationDaily), "OpeningCost", typeof(decimal), false),
        (typeof(ContainerValuationDaily), "ReturnRatio", typeof(decimal), false),
        (typeof(ContainerValuationDaily), "PricedContentShare", typeof(decimal), false),
        (typeof(ContainerValuationDaily), "CalculatedAtUtc", typeof(DateTime), false),

        // collections
        (typeof(Collection), "Identifier", typeof(int), false),
        (typeof(Collection), "GameIdentifier", typeof(short), false),
        (typeof(Collection), "SourceKey", typeof(string), false),
        (typeof(Collection), "Name", typeof(string), false),
        (typeof(Collection), "Slug", typeof(string), false),
        (typeof(Collection), "ImageSourceUrl", typeof(string), true),
        (typeof(Collection), "ReleasedOn", typeof(DateOnly), true),
        (typeof(Collection), "CreatedAtUtc", typeof(DateTime), false),

        // collection_items
        (typeof(CollectionItem), "CollectionIdentifier", typeof(int), false),
        (typeof(CollectionItem), "ItemIdentifier", typeof(int), false),
    ];

    [Fact]
    public void Every_column_of_section_2_1_has_a_property_of_the_matching_type_and_nullability()
    {
        var violations = new List<string>();
        foreach (var (entityType, propertyName, expectedType, expectedNullable) in ExpectedColumns)
        {
            var property = entityType.GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
            var label = $"{entityType.Name}.{propertyName}";
            if (property is null)
            {
                violations.Add($"{label} is missing.");
                continue;
            }

            var actualType = property.PropertyType;
            var actualNullable = IsNullable(property);
            var expectedPropertyType = expectedNullable && expectedType.IsValueType
                ? typeof(Nullable<>).MakeGenericType(expectedType)
                : expectedType;

            if (actualType != expectedPropertyType)
            {
                violations.Add($"{label} is {actualType.Name}, expected {expectedPropertyType.Name}.");
            }
            else if (!expectedType.IsValueType && actualNullable != expectedNullable)
            {
                violations.Add($"{label} nullability is {actualNullable}, expected {expectedNullable}.");
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Every_scalar_property_of_an_entity_is_listed_in_section_2_1()
    {
        var expectedColumns = ExpectedColumns
            .Select(column => $"{column.Entity.Name}.{column.Property}")
            .ToHashSet(StringComparer.Ordinal);

        var unlisted = typeof(Game).Assembly.GetTypes()
            .Where(type => type.IsClass && type.Namespace == typeof(Game).Namespace)
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(property => !IsNavigation(property))
                .Select(property => $"{type.Name}.{property.Name}"))
            .Where(name => !expectedColumns.Contains(name))
            .ToList();

        Assert.True(unlisted.Count == 0, string.Join(Environment.NewLine, unlisted));
    }

    /// <summary>A navigation property refers to another entity (or a list of them), not to a column.</summary>
    private static bool IsNavigation(PropertyInfo property)
    {
        var type = property.PropertyType;
        if (type.IsGenericType)
        {
            type = type.GetGenericArguments()[0];
        }

        return type.Namespace == typeof(Game).Namespace && !type.IsEnum;
    }

    private static bool IsNullable(PropertyInfo property) =>
        new NullabilityInfoContext().Create(property).WriteState == NullabilityState.Nullable;
}
