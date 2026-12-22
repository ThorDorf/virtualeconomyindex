#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>The reference price of the default variant of an item or a container.</summary>
internal sealed class SearchPriceRow
{
    public int EntityIdentifier { get; init; }

    public decimal Price { get; init; }

    public DateTime CalculatedAtUtc { get; init; }

    public decimal? ChangePercent7Days { get; init; }
}
