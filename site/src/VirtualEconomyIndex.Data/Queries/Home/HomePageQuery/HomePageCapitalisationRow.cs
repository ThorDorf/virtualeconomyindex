namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>A row of the capitalisation statement. The column aliases of the SQL equal these property names.</summary>
internal sealed class HomePageCapitalisationRow
{
    public short GameIdentifier { get; init; }

    public bool IsLatest { get; init; }

    public decimal ListedValue { get; init; }
}
