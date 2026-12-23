namespace VirtualEconomyIndex.Worker.ExchangeCatalogue;

/// <summary>Where the items of a game with its own exchange are written.</summary>
/// <param name="GameSlug"><c>games.slug</c> of the game.</param>
/// <param name="ItemClassKey"><c>item_classes.class_key</c> of the items in that game.</param>
/// <param name="MarketplaceSlugs"><c>marketplaces.slug</c> of every exchange of the game; each gets the same mappings.</param>
/// <param name="CategoryNames">Every top-level category, in the order of the lists.</param>
/// <param name="BatchSize">Items written per transaction (at most 1,000, TECH-3).</param>
/// <param name="PictureAddressPattern">The address of the picture of an item, with <c>{0}</c> for its <see cref="ExchangeCatalogueItem.Picture"/>; null for a game without pictures.</param>
public sealed record ExchangeCatalogueTarget(
    string GameSlug,
    string ItemClassKey,
    IReadOnlyList<string> MarketplaceSlugs,
    IReadOnlyList<string> CategoryNames,
    int BatchSize,
    string? PictureAddressPattern = null);

/// <summary>One item as the source lists it.</summary>
/// <param name="SourceKey">The stable key of the item (<c>items.source_key</c>).</param>
/// <param name="Name">The display name.</param>
/// <param name="CategoryName">One of <see cref="ExchangeCatalogueTarget.CategoryNames"/>.</param>
/// <param name="AttributesJson">The facts of the game about the item, from <c>GameAttributeSerializer</c>, or null.</param>
/// <param name="Variants">What is priced; the first is the default.</param>
public sealed record ExchangeCatalogueItem(
    string SourceKey,
    string Name,
    string CategoryName,
    string? AttributesJson,
    IReadOnlyList<ExchangeCatalogueVariant> Variants)
{
    /// <summary>An item with one price, whose key is also its identifier at the exchange.</summary>
    public ExchangeCatalogueItem(string sourceKey, string name, string categoryName, string attributesJson)
        : this(sourceKey, name, categoryName, attributesJson, [new ExchangeCatalogueVariant("Standard", sourceKey)])
    {
    }

    /// <summary>What names the picture of the item at the source; null when the source has none.</summary>
    public string? Picture { get; init; }
}

/// <summary>One priced version of an item.</summary>
/// <param name="Label">The name of the version; also its slug.</param>
/// <param name="ExternalItemIdentifier">Its identifier at the exchange, by which prices are matched.</param>
/// <param name="AttributesJson">The facts of the game about the version, or null.</param>
public sealed record ExchangeCatalogueVariant(string Label, string ExternalItemIdentifier, string? AttributesJson = null);
