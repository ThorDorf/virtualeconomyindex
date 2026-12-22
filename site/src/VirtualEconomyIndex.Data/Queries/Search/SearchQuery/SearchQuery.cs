using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>
/// Searches in at most 3 statements: the ranked documents (full-text index <c>ft_search_documents_title_search_text</c>
/// or prefix index <c>ix_search_documents_title</c>), then the reference prices of the item and container results.
/// Not cached: the search page is not cached (architecture section 3.3).
/// </summary>
internal sealed class SearchQuery(VirtualEconomyIndexDbContext context) : ISearchQuery
{
    internal const int MinimumTextLength = 2;
    internal const int MaximumTextLength = 80;
    internal const int MinimumLimit = 1;
    internal const int MaximumLimit = 50;

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    // The text is always a parameter. Both MATCH expressions are identical so MySQL computes the score once.
    private const string SearchSql = """
        SELECT
            document.document_type AS DocumentType,
            document.entity_identifier AS EntityIdentifier,
            document.title AS Title,
            document.url_path AS UrlPath,
            document.image_file_name AS ImageFileName,
            game.slug AS GameSlug,
            native_currency.code AS NativeCurrencyCode,
            (document.title LIKE {1}) AS IsPrefixMatch
        FROM search_documents AS document
        LEFT JOIN games AS game ON game.identifier = document.game_identifier
        LEFT JOIN currencies AS native_currency ON native_currency.identifier = game.native_currency_identifier
        LEFT JOIN page_index_states AS page ON page.url_path = document.url_path
        WHERE (game.identifier IS NULL OR game.is_released = 1 OR document.document_type = 'Content')
            AND (MATCH(document.title, document.search_text) AGAINST ({0} IN NATURAL LANGUAGE MODE) > 0
                OR document.title LIKE {1})
            AND ({2} IS NULL OR document.document_type = {2})
            AND ({3} IS NULL OR game.slug = {3})
            AND (document.document_type NOT IN ('Item', 'Container', 'Collection', 'Index') OR page.state <> 'Hidden')
        ORDER BY
            MATCH(document.title, document.search_text) AGAINST ({0} IN NATURAL LANGUAGE MODE) DESC,
            (document.title LIKE {1}) DESC,
            document.popularity_score DESC,
            document.title,
            document.identifier
        LIMIT {4}
        """;

    public async Task<SearchReadModel> GetAsync(
        string text,
        string? gameSlug,
        SearchDocumentType? documentType,
        int limit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, MinimumLimit);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, MaximumLimit);

        var trimmed = text.Trim();
        if (trimmed.Length is < MinimumTextLength or > MaximumTextLength)
        {
            return new SearchReadModel(trimmed, []);
        }

        var rows = await context.Database
            .SqlQueryRaw<SearchResultRow>(
                SearchSql,
                trimmed,
                EscapeLikePattern(trimmed) + "%",
                (object?)documentType?.ToString() ?? DBNull.Value,
                (object?)gameSlug ?? DBNull.Value,
                limit)
            .ToListAsync(cancellationToken);

        var prices = await ReadPricesAsync(rows, cancellationToken);

        var results = rows
            .Select(row =>
            {
                var documentTypeValue = Enum.Parse<SearchDocumentType>(row.DocumentType);
                var price = documentTypeValue is SearchDocumentType.Item or SearchDocumentType.Container
                    && prices.TryGetValue((documentTypeValue, row.EntityIdentifier), out var found)
                        ? found
                        : null;

                return new SearchResultReadModel(
                    documentTypeValue,
                    row.EntityIdentifier,
                    row.Title,
                    row.UrlPath,
                    row.ImageFileName,
                    row.GameSlug,
                    row.IsPrefixMatch,
                    price is null
                        ? null
                        : new PriceReadModel(
                            price.Price,
                            row.NativeCurrencyCode ?? ReferenceCurrencyCode,
                            null,
                            null,
                            DateTime.SpecifyKind(price.CalculatedAtUtc, DateTimeKind.Utc)),
                    price?.ChangePercent7Days);
            })
            .ToList();

        return new SearchReadModel(trimmed, results);
    }

    /// <summary>Escapes <c>\</c>, <c>%</c> and <c>_</c> so the text is matched literally by <c>LIKE</c>.</summary>
    internal static string EscapeLikePattern(string text) => text
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal);

    /// <summary>
    /// One statement for the item results and one for the container results, each by primary key and joined to the reference
    /// price of the default variant. Neither runs without results of its kind.
    /// </summary>
    private async Task<Dictionary<(SearchDocumentType DocumentType, int EntityIdentifier), SearchPriceRow>> ReadPricesAsync(
        List<SearchResultRow> rows,
        CancellationToken cancellationToken)
    {
        var itemIdentifiers = rows
            .Where(row => row.DocumentType == nameof(SearchDocumentType.Item))
            .Select(row => row.EntityIdentifier)
            .ToList();
        var containerIdentifiers = rows
            .Where(row => row.DocumentType == nameof(SearchDocumentType.Container))
            .Select(row => row.EntityIdentifier)
            .ToList();

        var prices = new Dictionary<(SearchDocumentType, int), SearchPriceRow>();
        var items = context.Set<Item>().AsNoTracking();
        if (itemIdentifiers.Count > 0)
        {
            var found = await (
                    from item in items
                    join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                        on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
                    where referencePrice.Price != null && itemIdentifiers.Contains(item.Identifier)
                    select new SearchPriceRow
                    {
                        EntityIdentifier = item.Identifier,
                        Price = referencePrice.Price!.Value,
                        CalculatedAtUtc = referencePrice.CalculatedAtUtc,
                        ChangePercent7Days = referencePrice.ChangePercent7Days,
                    })
                .ToListAsync(cancellationToken);
            foreach (var row in found)
            {
                prices[(SearchDocumentType.Item, row.EntityIdentifier)] = row;
            }
        }

        if (containerIdentifiers.Count > 0)
        {
            var found = await (
                    from container in context.Set<Container>().AsNoTracking()
                    join item in items on container.ItemIdentifier equals item.Identifier
                    join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                        on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
                    where referencePrice.Price != null && containerIdentifiers.Contains(container.Identifier)
                    select new SearchPriceRow
                    {
                        EntityIdentifier = container.Identifier,
                        Price = referencePrice.Price!.Value,
                        CalculatedAtUtc = referencePrice.CalculatedAtUtc,
                        ChangePercent7Days = referencePrice.ChangePercent7Days,
                    })
                .ToListAsync(cancellationToken);
            foreach (var row in found)
            {
                prices[(SearchDocumentType.Container, row.EntityIdentifier)] = row;
            }
        }

        return prices;
    }
}
