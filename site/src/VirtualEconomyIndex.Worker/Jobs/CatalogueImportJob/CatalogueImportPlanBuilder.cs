using System.Globalization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Slugs;
using VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// Turns a <see cref="CounterStrike2CatalogueSnapshot"/> into the rows of <c>rarities</c>, <c>item_categories</c>,
/// <c>items</c> and <c>item_variants</c> (task ING-020 steps 4 to 7, data model sections 2.1 and 4). Pure: no database,
/// no clock, the same snapshot always gives the same plan.
/// </summary>
public static class CatalogueImportPlanBuilder
{
    /// <summary>The slug of the only variant of an item (data model section 4).</summary>
    public const string StandardVariantSlug = "standard";

    /// <summary>The <c>item_classes.class_key</c> values the plan uses besides <see cref="CatalogueItemClassKeys"/>.</summary>
    public const string WeaponSkinClassKey = "WeaponSkin";

    public const string KnifeClassKey = "Knife";

    public const string GlovesClassKey = "Gloves";

    public const string ContainerClassKey = "Container";

    /// <summary>The classes whose items the shrink guard counts (task ING-020 step 3).</summary>
    public static readonly IReadOnlyList<string> SkinClassKeys = [WeaponSkinClassKey, KnifeClassKey, GlovesClassKey];

    /// <summary>
    /// The classes that get one top-level category each, in this order (task ING-020 step 5): stickers, agents, charms,
    /// patches, music kits, graffiti and keys.
    /// </summary>
    public static readonly IReadOnlyList<string> SimpleClassKeys =
    [
        CatalogueItemClassKeys.Sticker,
        CatalogueItemClassKeys.Agent,
        CatalogueItemClassKeys.Charm,
        CatalogueItemClassKeys.Patch,
        CatalogueItemClassKeys.MusicKit,
        CatalogueItemClassKeys.Graffiti,
        CatalogueItemClassKeys.Key,
    ];

    private const string CategoryEntityType = "ItemCategory";
    private const string VariantEntityType = "ItemVariant";
    private const char PathSeparator = '/';

    private static readonly string[] ReleaseDateFormats = ["yyyy/MM/dd", "yyyy-MM-dd"];

    private static readonly int ExteriorCount = Enum.GetValues<Exterior>().Length;

    private static readonly Dictionary<string, Exterior> ExteriorByLabel = Enum.GetValues<Exterior>()
        .ToDictionary(ExteriorFloatBands.GetLabel, exterior => exterior, StringComparer.OrdinalIgnoreCase);

    /// <summary>Builds the plan.</summary>
    /// <param name="snapshot">The catalogue.</param>
    /// <param name="knifeCategorySourceKey">The source's weapon category whose skins are knives.</param>
    /// <param name="glovesCategorySourceKey">The source's weapon category whose skins are gloves.</param>
    /// <param name="pluralNameByClassKey">
    /// <c>item_classes.plural_name</c> by <c>class_key</c>; the name of the top-level category of each simple class.
    /// </param>
    /// <exception cref="CatalogueImportException">
    /// A top-level category slug is reserved (data model section 4), or a simple class has no <c>item_classes</c> row.
    /// </exception>
    public static CatalogueImportPlan Build(
        CounterStrike2CatalogueSnapshot snapshot,
        string knifeCategorySourceKey,
        string glovesCategorySourceKey,
        IReadOnlyDictionary<string, string> pluralNameByClassKey)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(pluralNameByClassKey);

        var categories = new CategoryCollector();
        var items = new Dictionary<string, PlannedItem>(StringComparer.Ordinal);
        var usedMarketHashNames = new HashSet<string>(StringComparer.Ordinal);
        var skippedRecordCount = 0;
        var droppedVariantCount = 0;

        var variantsBySkin = snapshot.Variants
            .GroupBy(variant => variant.SkinSourceKey, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);

        foreach (var skin in snapshot.Skins)
        {
            if (!IsUsable(skin.SourceKey, skin.Name) || items.ContainsKey(skin.SourceKey))
            {
                skippedRecordCount++;
                continue;
            }

            var classKey = string.Equals(skin.CategorySourceKey, knifeCategorySourceKey, StringComparison.Ordinal) ? KnifeClassKey
                : string.Equals(skin.CategorySourceKey, glovesCategorySourceKey, StringComparison.Ordinal) ? GlovesClassKey
                : WeaponSkinClassKey;
            var categoryPath = categories.AddSkinCategory(skin.CategoryName, skin.WeaponName, classKey);
            var sourceVariants = variantsBySkin.GetValueOrDefault(skin.SourceKey) ?? [];
            var variants = PlanSkinVariants(sourceVariants, usedMarketHashNames, ref droppedVariantCount);
            items.Add(skin.SourceKey, new PlannedItem(
                skin.SourceKey,
                classKey,
                categoryPath,
                EmptyToNull(skin.RarityKey),
                skin.Name,
                EmptyToNull(skin.ImageUrl),
                null,
                new CounterStrike2ItemAttributes(EmptyToNull(skin.WeaponName), EmptyToNull(skin.PatternName), skin.MinimumFloat, skin.MaximumFloat),
                variants));
        }

        foreach (var container in snapshot.Containers)
        {
            if (!IsUsable(container.SourceKey, container.Name) || items.ContainsKey(container.SourceKey))
            {
                skippedRecordCount++;
                continue;
            }

            items.Add(container.SourceKey, new PlannedItem(
                container.SourceKey,
                ContainerClassKey,
                null,
                EmptyToNull(container.RarityKey),
                container.Name,
                EmptyToNull(container.ImageUrl),
                ParseReleaseDate(container.FirstSaleDate),
                null,
                PlanSingleVariant(container.MarketHashName, usedMarketHashNames, ref droppedVariantCount)));
        }

        foreach (var simpleItem in snapshot.SimpleItems)
        {
            if (!IsUsable(simpleItem.SourceKey, simpleItem.Name) || items.ContainsKey(simpleItem.SourceKey))
            {
                skippedRecordCount++;
                continue;
            }

            categories.AddSimpleClass(simpleItem.ItemClassKey);
            items.Add(simpleItem.SourceKey, new PlannedItem(
                simpleItem.SourceKey,
                simpleItem.ItemClassKey,
                null,
                EmptyToNull(simpleItem.RarityKey),
                simpleItem.Name,
                EmptyToNull(simpleItem.ImageUrl),
                null,
                null,
                PlanSingleVariant(simpleItem.MarketHashName, usedMarketHashNames, ref droppedVariantCount)));
        }

        var plannedCategories = categories.Build(pluralNameByClassKey);
        var simpleCategoryPaths = categories.SimpleClassPaths;
        var orderedItems = items.Values
            .Select(item => simpleCategoryPaths.TryGetValue(item.ItemClassKey, out var path) ? item with { CategoryPath = path } : item)
            .OrderBy(item => item.SourceKey, StringComparer.Ordinal)
            .ToList();

        return new CatalogueImportPlan(
            PlanRarities(snapshot),
            plannedCategories,
            orderedItems,
            skippedRecordCount,
            droppedVariantCount);
    }

    /// <summary>
    /// The sort order of a variant: normal, StatTrak, Souvenir (the quality dimension of
    /// <see cref="CounterStrike2VariantAttributes"/>), each from Factory New to Battle-Scarred.
    /// </summary>
    public static short GetSortOrder(CounterStrike2VariantAttributes attributes)
    {
        ArgumentNullException.ThrowIfNull(attributes);

        var dimensions = attributes.GetDimensions();
        var qualitySortOrder = dimensions[0].SortOrder;
        var exteriorSortOrder = dimensions.Count > 1 ? dimensions[1].SortOrder : 0;
        return (short)((qualitySortOrder * ExteriorCount) + exteriorSortOrder);
    }

    /// <summary>Parses a container's first sale date (<c>2013/09/20</c>); null when it is missing or not a date.</summary>
    public static DateOnly? ParseReleaseDate(string? value)
    {
        return DateOnly.TryParseExact(value, ReleaseDateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : null;
    }

    /// <summary>The slug, or the slug with <c>-2</c>, <c>-3</c>, … when it is taken; adds the result to <paramref name="usedSlugs"/>.</summary>
    public static string MakeUnique(string slug, ISet<string> usedSlugs)
    {
        ArgumentNullException.ThrowIfNull(usedSlugs);

        var candidate = slug;
        for (var number = 2; !usedSlugs.Add(candidate); number++)
        {
            candidate = SlugGenerator.WithSuffix(new Slug(slug), number).Value;
        }

        return candidate;
    }

    private static List<PlannedRarity> PlanRarities(CounterStrike2CatalogueSnapshot snapshot)
    {
        var references = snapshot.Skins.Select(skin => (Key: skin.RarityKey, Name: skin.RarityName))
            .Concat(snapshot.SimpleItems.Select(item => (Key: item.RarityKey, Name: item.RarityName)))
            .Concat(snapshot.Containers.SelectMany(container => container.Contents.Select(content => (Key: content.RarityKey, Name: content.RarityName))))
            .Concat(snapshot.Containers.Select(container => (Key: container.RarityKey, Name: (string?)null)));

        var names = new Dictionary<string, string?>(StringComparer.Ordinal);
        var order = new List<string>();
        foreach (var (key, name) in references)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                continue;
            }

            if (!names.TryGetValue(key, out var existingName))
            {
                names.Add(key, EmptyToNull(name));
                order.Add(key);
            }
            else if (existingName is null && !string.IsNullOrWhiteSpace(name))
            {
                names[key] = name;
            }
        }

        return order.Select(key => new PlannedRarity(key, names[key] ?? key)).ToList();
    }

    private static List<PlannedVariant> PlanSkinVariants(
        List<CatalogueVariant> sourceVariants,
        HashSet<string> usedMarketHashNames,
        ref int droppedVariantCount)
    {
        var candidates = new List<(string? MarketHashName, CounterStrike2VariantAttributes Attributes)>(sourceVariants.Count);
        foreach (var variant in sourceVariants)
        {
            if (variant.MarketHashName is not null && !usedMarketHashNames.Add(variant.MarketHashName))
            {
                droppedVariantCount++;
                continue;
            }

            Exterior? exterior = variant.ExteriorName is not null && ExteriorByLabel.TryGetValue(variant.ExteriorName, out var parsed)
                ? parsed
                : null;
            candidates.Add((variant.MarketHashName, new CounterStrike2VariantAttributes(exterior, variant.IsStatTrak, variant.IsSouvenir)));
        }

        // Stable: equal sort orders keep source order, and a variant with a market hash name comes before a catalogue-only one.
        var ordered = candidates
            .OrderBy(candidate => GetSortOrder(candidate.Attributes))
            .ThenBy(candidate => candidate.MarketHashName is null ? 1 : 0)
            .ToList();

        var usedSlugs = new HashSet<string>(StringComparer.Ordinal);
        var planned = new List<PlannedVariant>(ordered.Count);
        foreach (var (marketHashName, attributes) in ordered)
        {
            var label = attributes.GetVariantLabel();
            var slug = ordered.Count == 1 ? StandardVariantSlug : SlugGenerator.Generate(label, VariantEntityType, 0).Value;
            slug = MakeUnique(slug, usedSlugs);
            planned.Add(new PlannedVariant(marketHashName, label, slug, GetSortOrder(attributes), attributes));
        }

        return planned;
    }

    private static List<PlannedVariant> PlanSingleVariant(
        string? marketHashName,
        HashSet<string> usedMarketHashNames,
        ref int droppedVariantCount)
    {
        if (marketHashName is not null && !usedMarketHashNames.Add(marketHashName))
        {
            droppedVariantCount++;
            return [];
        }

        var attributes = new CounterStrike2VariantAttributes(null, false, false);
        return [new PlannedVariant(marketHashName, attributes.GetVariantLabel(), StandardVariantSlug, GetSortOrder(attributes), attributes)];
    }

    private static bool IsUsable(string sourceKey, string name) =>
        !string.IsNullOrWhiteSpace(sourceKey) && !string.IsNullOrWhiteSpace(name);

    private static string? EmptyToNull(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    private static string CategorySlug(string name, bool isTopLevel)
    {
        var slug = SlugGenerator.Generate(name, CategoryEntityType, 0);
        if (isTopLevel && SlugGenerator.IsReservedTopLevelCategorySlug(slug))
        {
            throw new CatalogueImportException(
                $"The top-level category '{name}' would have the reserved slug '{slug.Value}' (data model section 4).");
        }

        return slug.Value;
    }

    /// <summary>Collects the category tree in order of first use and the classes of the items below each category.</summary>
    private sealed class CategoryCollector
    {
        private readonly List<string> order = [];
        private readonly Dictionary<string, (string? ParentPath, string Slug, string Name)> categories = new(StringComparer.Ordinal);
        private readonly Dictionary<string, HashSet<string>> classesByPath = new(StringComparer.Ordinal);
        private readonly List<string> simpleClassKeys = [];

        public Dictionary<string, string> SimpleClassPaths { get; } = new(StringComparer.Ordinal);

        /// <summary>Adds the category of a skin and its weapon; returns the deepest path, or null when the skin has no category.</summary>
        public string? AddSkinCategory(string? categoryName, string? weaponName, string classKey)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                return null;
            }

            var topPath = CategorySlug(categoryName, isTopLevel: true);
            Add(topPath, null, topPath, categoryName, classKey);
            if (string.IsNullOrWhiteSpace(weaponName))
            {
                return topPath;
            }

            var childSlug = CategorySlug(weaponName, isTopLevel: false);
            var childPath = topPath + PathSeparator + childSlug;
            Add(childPath, topPath, childSlug, weaponName, classKey);
            return childPath;
        }

        public void AddSimpleClass(string classKey)
        {
            if (!simpleClassKeys.Contains(classKey, StringComparer.Ordinal))
            {
                simpleClassKeys.Add(classKey);
            }
        }

        public List<PlannedCategory> Build(IReadOnlyDictionary<string, string> pluralNameByClassKey)
        {
            var presentSimpleClasses = SimpleClassKeys.Where(simpleClassKeys.Contains)
                .Concat(simpleClassKeys.Where(classKey => !SimpleClassKeys.Contains(classKey)))
                .ToList();
            foreach (var classKey in presentSimpleClasses)
            {
                if (!pluralNameByClassKey.TryGetValue(classKey, out var pluralName) || string.IsNullOrWhiteSpace(pluralName))
                {
                    throw new CatalogueImportException($"The item class '{classKey}' has no item_classes row for this game.");
                }

                var path = CategorySlug(pluralName, isTopLevel: true);
                Add(path, null, path, pluralName, classKey);
                SimpleClassPaths[classKey] = path;
            }

            return order
                .Select(path =>
                {
                    var (parentPath, slug, name) = categories[path];
                    var classes = classesByPath[path];
                    return new PlannedCategory(path, parentPath, slug, name, classes.Count == 1 ? classes.Single() : null);
                })
                .ToList();
        }

        private void Add(string path, string? parentPath, string slug, string name, string classKey)
        {
            if (!categories.ContainsKey(path))
            {
                categories.Add(path, (parentPath, slug, name));
                classesByPath.Add(path, new HashSet<string>(StringComparer.Ordinal));
                order.Add(path);
            }

            classesByPath[path].Add(classKey);

            // A top-level category's class covers the items of its children too.
            if (parentPath is not null)
            {
                classesByPath[parentPath].Add(classKey);
            }
        }
    }
}
