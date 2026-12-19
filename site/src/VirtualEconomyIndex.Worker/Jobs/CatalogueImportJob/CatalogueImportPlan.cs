using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJob;

/// <summary>
/// The rows a snapshot stands for, computed without the database by <see cref="CatalogueImportPlanBuilder"/>. Every
/// import step reads its part of the plan.
/// </summary>
/// <param name="Rarities">Every rarity key the snapshot uses, in order of first use.</param>
/// <param name="Categories">The category tree, parents before their children.</param>
/// <param name="Items">One entry per source key, ordered by source key (ordinal), which is the order slug collisions are resolved in.</param>
/// <param name="SkippedRecordCount">Records without a source key or a name, and records whose source key was already used.</param>
/// <param name="DroppedVariantCount">Variants whose market hash name an earlier record already used.</param>
public sealed record CatalogueImportPlan(
    IReadOnlyList<PlannedRarity> Rarities,
    IReadOnlyList<PlannedCategory> Categories,
    IReadOnlyList<PlannedItem> Items,
    int SkippedRecordCount,
    int DroppedVariantCount);

/// <summary>One <c>rarities</c> row: the key and the first name the snapshot gives it (the key when it gives none).</summary>
public sealed record PlannedRarity(string RarityKey, string Name);

/// <summary>One <c>item_categories</c> row.</summary>
/// <param name="Path"><c>rifles</c> or <c>rifles/ak-47</c>; the key of the row.</param>
/// <param name="ParentPath">Null at the top level.</param>
/// <param name="Slug">The last segment of <paramref name="Path"/>.</param>
/// <param name="Name">The display name.</param>
/// <param name="ItemClassKey">The class every item below the category has; null when the items have several classes.</param>
public sealed record PlannedCategory(string Path, string? ParentPath, string Slug, string Name, string? ItemClassKey);

/// <summary>One <c>items</c> row and its variants.</summary>
/// <param name="SourceKey">The stable key from the catalogue source.</param>
/// <param name="ItemClassKey">The <c>item_classes.class_key</c>.</param>
/// <param name="CategoryPath">The deepest category; null for containers.</param>
/// <param name="RarityKey">Null when the source gives none.</param>
/// <param name="Name">The display name, for example <c>AK-47 | Redline</c>.</param>
/// <param name="ImageSourceUrl">The image address as the source gives it.</param>
/// <param name="ReleasedOn">The first sale date of a container; null for every other record (the source gives none).</param>
/// <param name="Attributes">The Counter-Strike 2 item attributes of a skin; null for other items.</param>
/// <param name="Variants">The variants in <c>sort_order</c>.</param>
public sealed record PlannedItem(
    string SourceKey,
    string ItemClassKey,
    string? CategoryPath,
    string? RarityKey,
    string Name,
    string? ImageSourceUrl,
    DateOnly? ReleasedOn,
    CounterStrike2ItemAttributes? Attributes,
    IReadOnlyList<PlannedVariant> Variants);

/// <summary>One <c>item_variants</c> row.</summary>
/// <param name="MarketHashName">The key of the row; null on catalogue-only records, which are keyed by item and slug.</param>
/// <param name="Label">Optional <c>StatTrak</c> or <c>Souvenir</c> followed by the exterior name.</param>
/// <param name="Slug">The slug a new row gets: <c>standard</c> for an item with one variant, otherwise generated from the label.</param>
/// <param name="SortOrder">Normal, StatTrak, Souvenir, each from Factory New to Battle-Scarred.</param>
/// <param name="Attributes">The Counter-Strike 2 variant attributes.</param>
public sealed record PlannedVariant(
    string? MarketHashName,
    string Label,
    string Slug,
    short SortOrder,
    CounterStrike2VariantAttributes Attributes);
