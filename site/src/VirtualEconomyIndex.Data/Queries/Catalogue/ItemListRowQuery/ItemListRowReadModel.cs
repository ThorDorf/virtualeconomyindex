namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One item of a list, with only what its filters ask about.</summary>
/// <param name="Identifier">The item.</param>
/// <param name="Name">Its name.</param>
/// <param name="CategoryPath">The path of its own category, such as <c>rifles/ak-47</c>.</param>
/// <param name="CategoryName">The name of that category.</param>
/// <param name="Rarity">Its rarity, or null.</param>
/// <param name="Price">The reference price of the default variant, or null.</param>
/// <param name="VariantPrices">The reference price by variant slug for the variants asked for; the price is null when nobody sells it.</param>
public sealed record ItemListRowReadModel(
    int Identifier,
    string Name,
    string CategoryPath,
    string CategoryName,
    ItemListRarityReadModel? Rarity,
    decimal? Price,
    IReadOnlyDictionary<string, decimal?> VariantPrices)
{
    private const string NameSeparator = " | ";

    /// <summary>The price the list shows under this filter: that of the chosen variant, or of the default one.</summary>
    public decimal? PriceUnder(ItemListFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return filter.VariantSlug is { } slug ? VariantPrices.GetValueOrDefault(slug) : Price;
    }

    /// <summary>Whether <see cref="IItemListQuery"/> would list this item: the rules of its SQL for the filters a visitor can choose.</summary>
    public bool Matches(ItemListFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var price = PriceUnder(filter);
        return (filter.VariantSlug is null || VariantPrices.ContainsKey(filter.VariantSlug))
            && (filter.RarityKey is null || string.Equals(Rarity?.Key, filter.RarityKey, StringComparison.OrdinalIgnoreCase))
            && (filter.NameSubject is null
                || Contains(NameSeparator + filter.NameSubject + " (")
                || Contains(NameSeparator + filter.NameSubject + NameSeparator))
            && (filter.NameFinish is null || Contains("(" + filter.NameFinish + ")") || Contains("(" + filter.NameFinish + ","))
            && (filter.NameEnding is null || Name.EndsWith(NameSeparator + filter.NameEnding, StringComparison.OrdinalIgnoreCase))
            && (filter.MinimumPrice is null || price >= filter.MinimumPrice)
            && (filter.MaximumPrice is null || price <= filter.MaximumPrice);
    }

    private bool Contains(string part) => Name.Contains(part, StringComparison.OrdinalIgnoreCase);
}

/// <summary>A rarity as the catalogue has it. A trading card without a row in <c>rarities</c> has the name its source gives as the key too, and no colour.</summary>
public sealed record ItemListRarityReadModel(string Key, string Name, string? ColourHex, int SortOrder);
