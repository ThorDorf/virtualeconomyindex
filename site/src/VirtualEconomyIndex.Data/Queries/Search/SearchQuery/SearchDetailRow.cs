#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>The picture of an item or a container and the reference price of its default variant, if it has one.</summary>
internal sealed class SearchDetailRow
{
    public int EntityIdentifier { get; init; }

    public string? ImageSourceUrl { get; init; }

    public decimal? Price { get; init; }

    public DateTime? CalculatedAtUtc { get; init; }

    public decimal? ChangePercent7Days { get; init; }
}
