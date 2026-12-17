using System.Reflection;
using System.Text.RegularExpressions;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue.Entities;

public sealed class CatalogueEntityShapeTests
{
    private const int ExpectedEntityCount = 13;

    private static readonly Regex IdentifierSuffixPattern = new(@"Id($|[A-Z])", RegexOptions.CultureInvariant);

    [Fact]
    public void Catalogue_namespace_contains_the_thirteen_entities()
    {
        Assert.Equal(ExpectedEntityCount, CatalogueEntityTypes().Count());
    }

    [Fact]
    public void Every_catalogue_entity_is_a_public_class_with_a_public_parameterless_constructor()
    {
        var violations = new List<string>();
        foreach (var entityType in CatalogueEntityTypes())
        {
            if (!entityType.IsPublic || entityType.IsAbstract)
            {
                violations.Add($"{entityType.Name} is not a public, non-abstract class.");
            }

            if (entityType.GetConstructor(Type.EmptyTypes) is null)
            {
                violations.Add($"{entityType.Name} has no public parameterless constructor.");
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void Every_property_is_an_auto_property_with_public_getter_and_setter()
    {
        var violations = new List<string>();
        foreach (var entityType in CatalogueEntityTypes())
        {
            foreach (var property in entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            {
                var backingField = entityType.GetField(
                    $"<{property.Name}>k__BackingField",
                    BindingFlags.NonPublic | BindingFlags.Instance);

                if (property.GetMethod is null || property.SetMethod is null || backingField is null)
                {
                    violations.Add($"{entityType.Name}.{property.Name} is not an auto-property with get and set.");
                }
            }
        }

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    [Fact]
    public void No_property_name_contains_Id_as_a_word_such_as_ItemId()
    {
        var violations = CatalogueEntityTypes()
            .SelectMany(entityType => entityType.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(property => IdentifierSuffixPattern.IsMatch(property.Name))
                .Select(property => $"{entityType.Name}.{property.Name}"))
            .ToList();

        Assert.True(violations.Count == 0, string.Join(Environment.NewLine, violations));
    }

    // The namespace also holds value objects, rules and calculators (workstream convention 1), so the entities
    // are listed by name instead of discovered from the namespace.
    internal static readonly Type[] EntityTypes =
    [
        typeof(Collection),
        typeof(CollectionItem),
        typeof(Container),
        typeof(ContainerContent),
        typeof(ContainerRarityOdds),
        typeof(ContainerValuationDaily),
        typeof(Game),
        typeof(Item),
        typeof(ItemCategory),
        typeof(ItemClass),
        typeof(ItemVariant),
        typeof(MarketplaceVariantMapping),
        typeof(Rarity),
    ];

    private static IEnumerable<Type> CatalogueEntityTypes() =>
        EntityTypes.Where(type => type.IsClass && type.Namespace == typeof(Game).Namespace);
}
