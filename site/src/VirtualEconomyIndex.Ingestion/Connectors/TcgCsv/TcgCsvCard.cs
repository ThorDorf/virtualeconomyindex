namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>One card or sealed product with a price, as the connector stages it: a line of its snapshot file.</summary>
/// <param name="ProductIdentifier">The product identifier at TCGplayer.</param>
/// <param name="SetIdentifier">The identifier of the set.</param>
/// <param name="SetName">The set name without the series code before it.</param>
/// <param name="SetReleasedOn">The day the set came out.</param>
/// <param name="Name">The name of the card without its number.</param>
/// <param name="Number">The number printed on the card; empty for a sealed product.</param>
/// <param name="Rarity">The rarity, or null.</param>
/// <param name="CardType">The kind of card, or null.</param>
/// <param name="Prices">The market price in United States dollars per finish; empty when the card has none today.</param>
/// <param name="IsSealed">Whether this is a sealed product, such as a booster box, and not a card.</param>
public sealed record TcgCsvCard(
    int ProductIdentifier,
    int SetIdentifier,
    string SetName,
    DateOnly SetReleasedOn,
    string Name,
    string Number,
    string? Rarity,
    string? CardType,
    IReadOnlyList<TcgCsvPrice> Prices,
    bool IsSealed = false);

/// <summary>The market price of one finish of a product.</summary>
/// <param name="ProductIdentifier">The product identifier at TCGplayer.</param>
/// <param name="Finish">The finish as the source names it, such as <c>Holofoil</c>.</param>
/// <param name="MarketPrice">The market price in United States dollars.</param>
public sealed record TcgCsvPrice(int ProductIdentifier, string Finish, decimal MarketPrice)
{
    /// <summary>The identifier by which a price finds its variant: a product has one price per finish.</summary>
    public string ExternalItemIdentifier => CreateExternalItemIdentifier(ProductIdentifier, Finish);

    public static string CreateExternalItemIdentifier(int productIdentifier, string finish) =>
        string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{productIdentifier}:{finish}");
}
