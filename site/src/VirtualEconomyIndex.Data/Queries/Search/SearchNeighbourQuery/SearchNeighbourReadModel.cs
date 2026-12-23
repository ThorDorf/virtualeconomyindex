#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>One item; the column aliases of the SQL equal these property names.</summary>
public sealed class SearchNeighbourReadModel
{
    public string? CategoryName { get; init; }

    public string Title { get; init; } = string.Empty;

    public string UrlPath { get; init; } = string.Empty;

    public string ImageSourceUrl { get; init; } = string.Empty;

    public decimal Price { get; init; }

    public string? NativeCurrencyCode { get; init; }
}
