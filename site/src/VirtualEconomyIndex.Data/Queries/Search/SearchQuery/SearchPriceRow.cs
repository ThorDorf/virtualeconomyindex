#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>The default variant reference price of an item, and of the container when the item belongs to one.</summary>
internal sealed class SearchPriceRow
{
    public int ItemIdentifier { get; init; }

    public int? ContainerIdentifier { get; init; }

    public decimal Price { get; init; }

    public DateTime CalculatedAtUtc { get; init; }

    public decimal? ChangePercent7Days { get; init; }
}
