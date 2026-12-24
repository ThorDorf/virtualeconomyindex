using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Queries.Search;
#pragma warning restore IDE0130

/// <summary>
/// Searches for what a nickname means (one statement for each group of games that has it), then the documents that hold every
/// word; only where there are none, the documents with a similar title (full-text index
/// <c>ft_search_documents_title_search_text</c>); then reads the reference prices of the item and of the container results.
/// Not cached: the search page is not cached (architecture section 3.3).
/// </summary>
internal sealed class SearchQuery(VirtualEconomyIndexDbContext context, SearchNicknames nicknames, IOptions<SearchQueryOptions> options) : ISearchQuery
{
    internal const int MinimumTextLength = 2;
    internal const int MaximumTextLength = 80;
    internal const int MinimumLimit = 1;
    internal const int MaximumLimit = 50;

    /// <summary>The part of the letter pairs of a misspelt text that a document must hold to be a candidate.</summary>
    private const double MinimumSharedPairsShare = 0.5;

    /// <summary>How many documents <see cref="SimilarTitleRanking"/> chooses from.</summary>
    private const int SimilarTitleCandidates = 200;

    /// <summary>Bounds the work for a long text without a match.</summary>
    private const int MaximumLetterPairs = 24;

    private const int EndLength = 3;
    private const int MinimumGameTextLength = 3;
    private const int MinimumJoinedWordsLength = 6;

    /// <summary>The last tier in which the title holds every word. After a nickname, looser matches are only noise.</summary>
    private const int LastTierOfWholeWordStarts = 4;

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    private const string SelectDocuments = """
        SELECT
            document.document_type AS DocumentType,
            document.entity_identifier AS EntityIdentifier,
            document.title AS Title,
            document.search_text AS SearchText,
            document.url_path AS UrlPath,
            document.image_file_name AS ImageFileName,
            game.slug AS GameSlug,
            native_currency.code AS NativeCurrencyCode,
        """;

    /// <summary>The share of the title that was typed counts, so "Abyssal whip" comes before a longer name with "whip" in it.</summary>
    private string Weight(int textLength) => string.Create(
        CultureInfo.InvariantCulture,
        $"""
        (COALESCE(document.popularity_score, 0)
                    + {options.Value.Weights.TitleShare} * LEAST(1, {textLength} / GREATEST(1, CHAR_LENGTH(document.title)))
                    + IF(native_currency.code IS NULL, {options.Value.Weights.DollarPrice}, {options.Value.Weights.GameCurrencyPrice}) * LOG10(1 + COALESCE(reference_price.price, 0)))
        """);

    private const string Limit = "LIMIT {2}";

    private const string TypeOrder =
        "CASE document.document_type WHEN 'Content' THEN 5 WHEN 'Item' THEN 4 WHEN 'Collection' THEN 3 WHEN 'Container' THEN 2 WHEN 'Game' THEN 0 ELSE 1 END";

    private const string FromDocuments = """
        FROM search_documents AS document
        LEFT JOIN games AS game ON game.identifier = document.game_identifier
        LEFT JOIN currencies AS native_currency ON native_currency.identifier = game.native_currency_identifier
        LEFT JOIN items AS item ON document.document_type = 'Item' AND item.identifier = document.entity_identifier
        LEFT JOIN item_categories AS category ON category.identifier = item.category_identifier
        LEFT JOIN reference_prices AS reference_price ON reference_price.variant_identifier = item.default_variant_identifier
        LEFT JOIN page_index_states AS page ON page.url_path = document.url_path
        WHERE (game.identifier IS NULL OR game.is_released = 1 OR document.document_type = 'Content')
            AND ({0} IS NULL OR document.document_type = {0})
            AND ({1} IS NULL OR game.slug = {1})
            AND (document.document_type NOT IN ('Item', 'Container', 'Collection', 'Index', 'ItemList') OR page.state <> 'Hidden'
                OR (document.document_type = 'ItemList' AND document.entity_identifier < 0))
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

        var rows = new List<SearchResultRow>();
        foreach (var (gameSlugs, meantText) in nicknames.WriteOut(trimmed, gameSlug))
        {
            rows.AddRange(await ReadRowsAsync(CompleteMatches(meantText, gameSlugs), gameSlug, documentType, limit, cancellationToken));
        }

        // Several games can use one nickname: the best of each comes first.
        rows = rows.OrderBy(row => row.Tier).ToList();
        var isNickname = rows.Count > 0;
        if (rows.Count < limit)
        {
            var literalRows = await ReadRowsAsync(CompleteMatches(searchText, null), gameSlug, documentType, limit, cancellationToken);
            rows.AddRange(literalRows.Where(row => !isNickname || row.Tier <= LastTierOfWholeWordStarts));
        }

        if (rows.Count == 0)
        {
            var candidates = await ReadRowsAsync(SimilarTitles(searchText), gameSlug, documentType, SimilarTitleCandidates, cancellationToken);
            rows = SimilarTitleRanking.Rank(candidates, searchText).Take(limit).ToList();
        }

        // A marketplace and the review written about it share one page.
        rows = rows.DistinctBy(row => row.UrlPath, StringComparer.Ordinal).Take(limit).ToList();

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

    /// <summary>
    /// The documents that hold every word of the text. A well-known item that is named comes first, then a game or a list, then the title
    /// decides: the whole title, whole words, its start, parts of words, and last the documents that need their search text
    /// to hold every word. Equally good titles are ordered in each game: the well-known items, then by weight, the categories shown last at the end, and the games take turns. The search text starts with the normalized title (<c>SearchDocumentBuilder</c>), so
    /// the filter compares plain columns and stays fast over every document. The full-text score is not used here: it counts pairs of letters, so long texts such as "Battle-Scarred" outrank "Kilowatt Case", and
    /// the index leaves out every pair with an "a" or an "i", so it cannot find "Titan" at all.
    /// </summary>
    private Statement CompleteMatches(SearchText searchText, IReadOnlyList<string>? gameSlugs)
    {
        var parameters = new Parameters();
        var ofGames = gameSlugs is null ? string.Empty : $"AND game.slug IN ({string.Join(", ", gameSlugs.Select(slug => parameters.Add(slug)))})";
        var title = SearchText.NormalizedColumn("document.title");
        // Compared without spaces, so "ak 47" is the start of "AK-47 | Redline".
        var joinedTitle = $"REPLACE({title}, ' ', '')";
        var joinedText = EscapeLikePattern(string.Concat(searchText.Words));
        // A card says "4/102" where its title says "004/102": the start of the title in every way to write the number.
        var writtenTexts = searchText.Words.Aggregate(new[] { string.Empty }, (texts, word) => [.. texts.SelectMany(_ => SearchText.CardNumberForms(word), (text, form) => text + form)]);
        var startsWithText = $"({string.Join(" OR ", writtenTexts.Select(text => $"{joinedTitle} LIKE {parameters.Add(EscapeLikePattern(text) + "%")}"))})";
        // "glock" is a whole word of "Glock-18 | Fade", so a hyphen ends a word here.
        // With more than one word the game may be one of them: "tf2 key". The slug has a binary collation,
        // which would make the whole comparison case-sensitive.
        var gameWords = searchText.Words.Count > 1 ? "COALESCE(CONCAT(game.short_name, ' ', game.slug COLLATE utf8mb4_0900_ai_ci), '')" : "''";
        var titleWords = $"CONCAT(' ', REPLACE(document.title, '-', ' '), ' ', {title}, ' ', {gameWords}, ' ')";
        var wholeWords = new List<string>();
        var startsOfWords = new List<string>();
        var partsOfTitle = new List<string>();
        var partsOfDocument = new List<string>();
        var ownWords = new List<string>();
        foreach (var word in searchText.Words)
        {
            // "sharks" means "Shark", and "case" means "CS2 Cases".
            var numberForms = SearchText.CardNumberForms(word);
            var stem = SearchText.Stem(numberForms[0]);
            var escaped = EscapeLikePattern(stem);
            var forms = new[] { word, stem, stem + "s" }.Concat(numberForms).Distinct(StringComparer.Ordinal);
            wholeWords.Add($"({string.Join(" OR ", forms.Select(form => $"{titleWords} LIKE {parameters.Add("% " + EscapeLikePattern(form) + " %")}"))})");
            startsOfWords.Add($"CONCAT(' ', {title}) LIKE {parameters.Add("% " + escaped + "%")}");
            partsOfTitle.Add($"{title} LIKE {parameters.Add("%" + escaped + "%")}");
            var holdsWord = HoldsWord(parameters, stem);
            if (stem.Length >= MinimumJoinedWordsLength)
            {
                // "biggrin" means "Big Grin".
                holdsWord = $"({holdsWord} OR {joinedTitle} LIKE {parameters.Add("%" + escaped + "%")})";
            }

            ownWords.Add(holdsWord);
            partsOfDocument.Add(searchText.Words.Count > 1 ? $"({holdsWord} OR CONCAT(' ', {gameWords}, ' ') LIKE {parameters.Add("% " + EscapeLikePattern(word) + " %")})" : holdsWord);
        }

        var joinedStems = EscapeLikePattern(string.Concat(searchText.Words.Select(SearchText.Stem)));
        var wholeTitle = $"({joinedTitle} LIKE {parameters.Add(joinedText)} OR {joinedTitle} LIKE {parameters.Add(joinedStems)})";
        var weight = Weight(searchText.Value.Length);
        var wellKnown = PlaceInList("item.slug", options.Value.WellKnownItems, parameters);
        var shownLast = PlaceInList("category.slug", options.Value.CategoriesShownLast, parameters);

        // "osrs" and "old" mean the game; "ring" does not mean Magic: The Gathering.
        var name = parameters.Add("% " + EscapeLikePattern(searchText.Value) + " %");
        var isNamed = $"CONCAT(document.search_text, ' ') LIKE {name}";
        var isGame = searchText.Value.Length >= MinimumGameTextLength
            ? $"({isNamed} OR {string.Join(" AND ", startsOfWords)})"
            : isNamed;

        var tier = $"""
            CASE
                    WHEN {wellKnown} > 0 AND {startsWithText} AND {string.Join(" AND ", wholeWords)} THEN -1
                    WHEN document.document_type = 'Game' AND {isGame} THEN 0
                    WHEN document.document_type = 'ItemList' AND {string.Join(" AND ", wholeWords)} THEN 0
                    WHEN document.document_type <> 'Content' AND {wholeTitle} THEN 1
                    WHEN {string.Join(" AND ", wholeWords)} THEN 2
                    WHEN {startsWithText} THEN 3
                    WHEN {string.Join(" AND ", startsOfWords)} THEN 4
                    WHEN {string.Join(" AND ", partsOfTitle)} THEN 5
                    ELSE 6
                END
            """;

        return new Statement(
            $"""
            {SelectDocuments}
                ({startsWithText}) AS IsPrefixMatch,
                {tier} AS Tier,
                {weight} AS Weight
            {FromDocuments}
                {ofGames}
                AND {string.Join(" AND ", partsOfDocument)}
                AND ({string.Join(" OR ", ownWords)})
            ORDER BY
                {tier},
                {TypeOrder},
                ROW_NUMBER() OVER (
                    PARTITION BY {tier}, {TypeOrder}, document.game_identifier
                    ORDER BY ({joinedTitle} LIKE {parameters.Add(joinedText)}) DESC, {wellKnown} = 0, {wellKnown}, {shownLast} > 0, {weight} DESC, document.title, document.identifier),
                ({joinedTitle} LIKE {parameters.Add(joinedText)}) DESC,
                {weight} DESC,
                document.title,
                document.identifier
            {Limit}
            """,
            parameters);
    }

    /// <summary>
    /// For text that no document holds, such as a misspelt name: the documents that could be meant, for
    /// <see cref="SimilarTitleRanking"/> to choose from. The full-text index and the first and last letters of each word give the
    /// candidates; a word the document holds counts with all its pairs of letters, another with the pairs the title holds.
    /// </summary>
    private Statement SimilarTitles(SearchText searchText)
    {
        var parameters = new Parameters();
        var candidates = new List<string>
        {
            $"MATCH(document.title, document.search_text) AGAINST ({parameters.Add(searchText.Value)} IN NATURAL LANGUAGE MODE)",
        };
        var shares = new List<string>();
        var pairCount = 0;
        foreach (var word in searchText.Words)
        {
            var pairs = SimilarTitleRanking.LetterPairs(word).Take(MaximumLetterPairs - pairCount).ToList();
            if (pairs.Count == 0)
            {
                continue;
            }

            pairCount += pairs.Count;
            foreach (var end in new[] { word[..Math.Min(EndLength, word.Length)], word[^Math.Min(EndLength, word.Length)..] })
            {
                candidates.Add($"document.title LIKE {parameters.Add("%" + EscapeLikePattern(end) + "%")}");
            }

            var sharedPairs = pairs.Select(pair => $"(document.title LIKE {parameters.Add("%" + EscapeLikePattern(pair) + "%")})");
            shares.Add($"IF({HoldsWord(parameters, word)}, {pairs.Count}, {string.Join(" + ", sharedPairs)})");
        }

        var share = shares.Count == 0 ? "0" : string.Join(" + ", shares);
        var minimumShare = Math.Max(1, (int)Math.Ceiling(pairCount * MinimumSharedPairsShare));
        return new Statement(
            $"""
            {SelectDocuments}
                FALSE AS IsPrefixMatch,
                7 AS Tier,
                {Weight(searchText.Value.Length)} AS Weight
            {FromDocuments}
                AND ({string.Join(" OR ", candidates)})
                AND ({share}) >= {parameters.Add(minimumShare)}
            ORDER BY
                ({share}) / ({parameters.Add(pairCount)} + CHAR_LENGTH(document.title)) DESC,
                document.popularity_score DESC,
                document.title,
                document.identifier
            {Limit}
            """,
            parameters);
    }

    /// <summary>The place, from 1, of the game and the slug in the lists of the games; 0 for a slug that is in none.</summary>
    private static string PlaceInList(string slugColumn, Dictionary<string, List<string>> slugsByGame, Parameters parameters)
    {
        var places = slugsByGame.SelectMany(game => game.Value.Select(slug => parameters.Add($"{game.Key}/{slug}"))).ToList();
        return places.Count == 0 ? "(0 + 0)" : $"COALESCE(FIELD(CONCAT(game.slug, '/', {slugColumn}), {string.Join(", ", places)}), 0)";
    }

    /// <summary>The title holds the word anywhere, or a word of the search text starts with it: "ak" is not in "StatTrak".</summary>
    private static string HoldsWord(Parameters parameters, string word)
    {
        var escaped = EscapeLikePattern(word);
        return $"(document.title LIKE {parameters.Add("%" + escaped + "%")} OR CONCAT(' ', document.search_text) LIKE {parameters.Add("% " + escaped + "%")})";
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
