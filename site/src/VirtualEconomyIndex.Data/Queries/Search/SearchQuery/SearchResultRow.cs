#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>A row of the search statement. The column aliases of the SQL equal these property names.</summary>
internal sealed class SearchResultRow
{
    public string DocumentType { get; init; } = string.Empty;

    public int EntityIdentifier { get; init; }

    public string Title { get; init; } = string.Empty;

    public string SearchText { get; init; } = string.Empty;

    public string UrlPath { get; init; } = string.Empty;

    public string? ImageFileName { get; init; }

    public string? GameSlug { get; init; }

    public string? NativeCurrencyCode { get; init; }

    public bool IsPrefixMatch { get; init; }

    /// <summary>How well the title matches, 0 being the best.</summary>
    public int Tier { get; init; }

    /// <summary>Orders equally good titles, the highest first (<see cref="SearchWeightOptions"/>).</summary>
    public double Weight { get; init; }
}
