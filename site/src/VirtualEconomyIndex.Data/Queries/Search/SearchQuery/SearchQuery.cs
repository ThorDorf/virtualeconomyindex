using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>
/// Searches in at most 4 statements: the documents that hold every word; only where there are none, the documents with a
/// similar title (full-text index <c>ft_search_documents_title_search_text</c>); then the reference prices of the item
/// and of the container results.
/// Not cached: the search page is not cached (architecture section 3.3).
/// </summary>
internal sealed class SearchQuery(VirtualEconomyIndexDbContext context) : ISearchQuery
{
    internal const int MinimumTextLength = 2;
    internal const int MaximumTextLength = 80;
    internal const int MinimumLimit = 1;
    internal const int MaximumLimit = 50;

    /// <summary>The part of the letter pairs of a misspelt text that a title must hold to be a result.</summary>
    private const double MinimumSharedPairsShare = 0.6;

    private const double MinimumShareOfBest = 0.8;

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    private const string SelectDocuments = """
        SELECT
            document.document_type AS DocumentType,
            document.entity_identifier AS EntityIdentifier,
            document.title AS Title,
            document.url_path AS UrlPath,
            document.image_file_name AS ImageFileName,
            game.slug AS GameSlug,
            native_currency.code AS NativeCurrencyCode,
        """;

    private const string Limit = "LIMIT {2}";

    private const string FromDocuments = """
        FROM search_documents AS document
        LEFT JOIN games AS game ON game.identifier = document.game_identifier
        LEFT JOIN currencies AS native_currency ON native_currency.identifier = game.native_currency_identifier
        LEFT JOIN items AS item ON document.document_type = 'Item' AND item.identifier = document.entity_identifier
        LEFT JOIN reference_prices AS reference_price ON reference_price.variant_identifier = item.default_variant_identifier
        LEFT JOIN page_index_states AS page ON page.url_path = document.url_path
        WHERE (game.identifier IS NULL OR game.is_released = 1 OR document.document_type = 'Content')
            AND ({0} IS NULL OR document.document_type = {0})
            AND ({1} IS NULL OR game.slug = {1})
            AND (document.document_type NOT IN ('Item', 'Container', 'Collection', 'Index') OR page.state <> 'Hidden')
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

        var searchText = SearchText.Parse(trimmed);
        if (searchText.Value.Length < MinimumTextLength)
        {
            return new SearchReadModel(trimmed, []);
        }

        var rows = await ReadRowsAsync(CompleteMatches(searchText), gameSlug, documentType, limit, cancellationToken);
        if (rows.Count == 0)
        {
            rows = KeepClosest(await ReadRowsAsync(SimilarTitles(searchText), gameSlug, documentType, limit, cancellationToken));
        }

        var details = await ReadDetailsAsync(rows, cancellationToken);

        var results = rows
            .Select(row =>
            {
                var documentTypeValue = Enum.Parse<SearchDocumentType>(row.DocumentType);
                var detail = documentTypeValue is SearchDocumentType.Item or SearchDocumentType.Container
                    && details.TryGetValue((documentTypeValue, row.EntityIdentifier), out var match)
                        ? match
                        : null;

                return new SearchResultReadModel(
                    documentTypeValue,
                    row.EntityIdentifier,
                    row.Title,
                    row.UrlPath,
                    row.ImageFileName,
                    row.GameSlug,
                    row.IsPrefixMatch,
                    detail?.Price is not { } price
                        ? null
                        : new PriceReadModel(
                            price,
                            row.NativeCurrencyCode ?? ReferenceCurrencyCode,
                            null,
                            null,
                            DateTime.SpecifyKind(detail.CalculatedAtUtc!.Value, DateTimeKind.Utc)),
                    detail?.Price is null ? null : detail.ChangePercent7Days,
                    detail?.ImageSourceUrl);
            })
            .ToList();

        return new SearchReadModel(trimmed, results);
    }

    /// <summary>Titles that share clearly fewer letter pairs than the best one are left out: nothing unrelated fills the page.</summary>
    internal static List<SearchResultRow> KeepClosest(List<SearchResultRow> rows)
    {
        var best = rows.Count == 0 ? 0 : rows.Max(row => row.SharedLetterPairs);
        return rows.Where(row => row.SharedLetterPairs >= best * MinimumShareOfBest).ToList();
    }

    /// <summary>
    /// The documents that hold every word of the text. A game comes first ("osrs"), then the title decides: the whole title, its start, whole
    /// words, parts of words, and last the documents that need their search text to hold every word. The search text starts with the normalized title
    /// (<c>SearchDocumentBuilder</c>), so the filter compares plain columns and stays fast over every document. The full-text score
    /// is not used here: it counts pairs of letters, so long texts such as "Battle-Scarred" outrank "Kilowatt Case", and
    /// the index leaves out every pair with an "a" or an "i", so it cannot find "Titan" at all.
    /// </summary>
    private static Statement CompleteMatches(SearchText searchText)
    {
        var parameters = new Parameters();
        var title = SearchText.NormalizedColumn("document.title");
        // Compared without spaces, so "ak 47" is the start of "AK-47 | Redline".
        var joinedTitle = $"REPLACE({title}, ' ', '')";
        var joinedText = EscapeLikePattern(string.Concat(searchText.Words));
        var start = parameters.Add(joinedText + "%");
        var startsOfWords = new List<string>();
        var partsOfTitle = new List<string>();
        var partsOfDocument = new List<string>();
        foreach (var word in searchText.Words.Select(EscapeLikePattern))
        {
            var part = parameters.Add("%" + word + "%");
            startsOfWords.Add($"CONCAT(' ', {title}) LIKE {parameters.Add("% " + word + "%")}");
            partsOfTitle.Add($"{title} LIKE {part}");
            partsOfDocument.Add($"(document.title LIKE {part} OR document.search_text LIKE {part})");
        }

        return new Statement(
            $"""
            {SelectDocuments}
                ({joinedTitle} LIKE {start}) AS IsPrefixMatch,
                0 AS SharedLetterPairs
            {FromDocuments}
                AND {string.Join(" AND ", partsOfDocument)}
            ORDER BY
                CASE
                    WHEN document.document_type = 'Game' THEN 0
                    WHEN {joinedTitle} LIKE {parameters.Add(joinedText)} THEN 0
                    WHEN {joinedTitle} LIKE {start} THEN 1
                    WHEN {string.Join(" AND ", startsOfWords)} THEN 2
                    WHEN {string.Join(" AND ", partsOfTitle)} THEN 3
                    ELSE 4
                END,
                CASE document.document_type WHEN 'Content' THEN 3 WHEN 'Item' THEN 2 WHEN 'Collection' THEN 1 ELSE 0 END,
                document.popularity_score DESC,
                reference_price.price DESC,
                CHAR_LENGTH(document.title),
                document.title,
                document.identifier
            {Limit}
            """,
            parameters);
    }

    /// <summary>
    /// For text that no document holds, such as a misspelt name: the full-text index gives the candidates, and those whose
    /// title holds most pairs of letters of the text are results, the closest title first.
    /// </summary>
    private static Statement SimilarTitles(SearchText searchText)
    {
        var parameters = new Parameters();
        var pairs = searchText.LetterPairs;
        var sharedPairs = pairs.Count == 0
            ? "0"
            : string.Join(" + ", pairs.Select(pair => $"(document.title LIKE {parameters.Add("%" + EscapeLikePattern(pair) + "%")})"));
        var minimumSharedPairs = Math.Max(1, (int)Math.Ceiling(pairs.Count * MinimumSharedPairsShare));

        return new Statement(
            $"""
            {SelectDocuments}
                FALSE AS IsPrefixMatch,
                ({sharedPairs}) AS SharedLetterPairs
            {FromDocuments}
                AND MATCH(document.title, document.search_text) AGAINST ({parameters.Add(searchText.Value)} IN NATURAL LANGUAGE MODE)
                AND ({sharedPairs}) >= {parameters.Add(minimumSharedPairs)}
            ORDER BY
                ({sharedPairs}) / ({parameters.Add(pairs.Count)} + CHAR_LENGTH(document.title)) DESC,
                document.popularity_score DESC,
                reference_price.price DESC,
                document.title,
                document.identifier
            {Limit}
            """,
            parameters);
    }

    private Task<List<SearchResultRow>> ReadRowsAsync(
        Statement statement,
        string? gameSlug,
        SearchDocumentType? documentType,
        int limit,
        CancellationToken cancellationToken)
    {
        object[] values =
        [
            (object?)documentType?.ToString() ?? DBNull.Value,
            (object?)gameSlug ?? DBNull.Value,
            limit,
            .. statement.Parameters.Values,
        ];
        return context.Database.SqlQueryRaw<SearchResultRow>(statement.Sql, values).ToListAsync(cancellationToken);
    }

    /// <summary>Escapes <c>\</c>, <c>%</c> and <c>_</c> so the text is matched literally by <c>LIKE</c>.</summary>
    internal static string EscapeLikePattern(string text) => text
        .Replace("\\", "\\\\", StringComparison.Ordinal)
        .Replace("%", "\\%", StringComparison.Ordinal)
        .Replace("_", "\\_", StringComparison.Ordinal);

    /// <summary>
    /// One statement for the item results and one for the container results, each by primary key: the picture and, where
    /// there is one, the reference price of the default variant. Neither runs without results of its kind.
    /// </summary>
    private async Task<Dictionary<(SearchDocumentType DocumentType, int EntityIdentifier), SearchDetailRow>> ReadDetailsAsync(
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

        var details = new Dictionary<(SearchDocumentType, int), SearchDetailRow>();
        var items = context.Set<Item>().AsNoTracking();
        if (itemIdentifiers.Count > 0)
        {
            var found = await (
                    from item in items
                    join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                        on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
                    from referencePrice in referencePrices.DefaultIfEmpty()
                    where itemIdentifiers.Contains(item.Identifier)
                    select new SearchDetailRow
                    {
                        EntityIdentifier = item.Identifier,
                        ImageSourceUrl = item.ImageSourceUrl,
                        Price = referencePrice.Price,
                        CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                        ChangePercent7Days = referencePrice.ChangePercent7Days,
                    })
                .ToListAsync(cancellationToken);
            foreach (var row in found)
            {
                details[(SearchDocumentType.Item, row.EntityIdentifier)] = row;
            }
        }

        if (containerIdentifiers.Count > 0)
        {
            var found = await (
                    from container in context.Set<Container>().AsNoTracking()
                    join item in items on container.ItemIdentifier equals item.Identifier
                    join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                        on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
                    from referencePrice in referencePrices.DefaultIfEmpty()
                    where containerIdentifiers.Contains(container.Identifier)
                    select new SearchDetailRow
                    {
                        EntityIdentifier = container.Identifier,
                        ImageSourceUrl = item.ImageSourceUrl,
                        Price = referencePrice.Price,
                        CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                        ChangePercent7Days = referencePrice.ChangePercent7Days,
                    })
                .ToListAsync(cancellationToken);
            foreach (var row in found)
            {
                details[(SearchDocumentType.Container, row.EntityIdentifier)] = row;
            }
        }

        return details;
    }

    private sealed record Statement(string Sql, Parameters Parameters);

    /// <summary>The values of one statement. What a visitor typed reaches the statement only through here.</summary>
    private sealed class Parameters
    {
        /// <summary>The document type, the game and the limit come first in every statement.</summary>
        private const int SharedParameterCount = 3;

        public List<object> Values { get; } = [];

        /// <summary>Adds a value and returns its placeholder.</summary>
        public string Add(object value)
        {
            Values.Add(value);
            return "{" + (SharedParameterCount + Values.Count - 1).ToString(CultureInfo.InvariantCulture) + "}";
        }
    }
}
