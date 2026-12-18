namespace VirtualEconomyIndex.Data.Queries;

/// <summary>
/// The variants a tool wants prices for, by identifier and by market hash name. Together at most
/// <see cref="MaximumEntries"/> entries (data model section 7, row <c>CalculatorPrices</c>).
/// </summary>
public sealed record CalculatorPricesRequest(
    string GameSlug,
    IReadOnlyList<int> VariantIdentifiers,
    IReadOnlyList<string> MarketHashNames)
{
    /// <summary>The most identifiers and names one request may carry together.</summary>
    public const int MaximumEntries = 200;
}
