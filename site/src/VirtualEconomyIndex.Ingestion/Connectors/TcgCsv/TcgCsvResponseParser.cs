using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Ingestion.Connectors.TcgCsv;

/// <summary>Reads the responses of TCGCSV (<c>docs/expansion/sources/pokemon-cards.md</c>, <c>docs/expansion/sources/yu-gi-oh-cards.md</c>). An answer without <c>results</c> is an error.</summary>
internal static partial class TcgCsvResponseParser
{
    private const string NumberField = "Number";
    private const string MissingNumber = "N/A";
    private const string RarityField = "Rarity";
    private const string CardTypeField = "Card Type";

    /// <summary>Only a card has one of these; a product with one and without a number is a card with a gap in its data.</summary>
    private static readonly string[] CardFields = [RarityField, CardTypeField, "HP", "Stage", "RetreatCost"];

    public static async Task<IReadOnlyList<TcgCsvSet>> ParseSetsAsync(Stream body, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        List<TcgCsvSet> sets = [];
        foreach (JsonElement set in ReadResults(document).EnumerateArray())
        {
            if (TryGetInt32(set, "groupId", out int identifier)
                && GetText(set, "name") is { } name
                && DateTime.TryParse(GetText(set, "publishedOn"), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime publishedOn))
            {
                sets.Add(new TcgCsvSet(identifier, name, DateOnly.FromDateTime(publishedOn)));
            }
        }

        return sets;
    }

    /// <summary>The cards of a set, also those without a market price today, because the names of the others depend on them, and the sealed products where the options ask for them. A sealed product carries no number.</summary>
    public static async Task<IReadOnlyList<TcgCsvCard>> ParseCardsAsync(
        Stream body,
        TcgCsvSet set,
        ILookup<int, TcgCsvPrice> prices,
        TcgCsvOptions options,
        CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        bool isReadForSealedProductsOnly = options.ExcludedSets.Contains(set.Name);
        List<TcgCsvCard> cards = [];
        foreach (JsonElement product in ReadResults(document).EnumerateArray())
        {
            if (!TryGetInt32(product, "productId", out int identifier) || GetText(product, "name") is not { } name)
            {
                continue;
            }

            string? number = GetExtendedText(product, NumberField);
            string? rarity = GetExtendedText(product, RarityField);
            if (number is null && options.IncludeSealedProducts && IsSealedProduct(product, name, options))
            {
                cards.Add(new TcgCsvCard(identifier, set.Identifier, GetDisplayName(set.Name), set.PublishedOn, CollapseSpaces(name), string.Empty, null, null, [.. prices[identifier]], IsSealed: true));
                continue;
            }

            if (isReadForSealedProductsOnly || number is null or MissingNumber || (rarity is not null && options.ExcludedRarities.Contains(rarity)))
            {
                continue;
            }

            cards.Add(new TcgCsvCard(
                identifier,
                set.Identifier,
                GetDisplayName(set.Name),
                set.PublishedOn,
                RemoveNumber(name, number),
                number,
                rarity,
                GetExtendedText(product, CardTypeField),
                [.. prices[identifier]]));
        }

        return cards;
    }

    /// <summary>
    /// The finishes with a market price. The source leaves it empty when too few copies were sold, and it is left out here when the
    /// cheapest offer is more than <paramref name="maximumOfferRatio"/> times higher.
    /// </summary>
    public static async Task<IReadOnlyList<TcgCsvPrice>> ParsePricesAsync(Stream body, decimal maximumOfferRatio, CancellationToken cancellationToken)
    {
        using JsonDocument document = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);
        List<TcgCsvPrice> prices = [];
        HashSet<string> seen = new(StringComparer.Ordinal);
        foreach (JsonElement row in ReadResults(document).EnumerateArray())
        {
            if (TryGetInt32(row, "productId", out int identifier)
                && GetText(row, "subTypeName") is { } finish
                && GetPrice(row, "marketPrice") is { } price
                && !(GetPrice(row, "lowPrice") > price * maximumOfferRatio)
                && new TcgCsvPrice(identifier, finish, price) is var entry
                && seen.Add(entry.ExternalItemIdentifier))
            {
                prices.Add(entry);
            }
        }

        return prices;
    }

    /// <summary>
    /// "SWSH07: Evolving Skies" is shown as "Evolving Skies" and "SM - Team Up" as "Team Up". Only a series code is removed:
    /// "Hidden Fates: Shiny Vault" and "Shining Fates: Shiny Vault" are two sets.
    /// </summary>
    internal static string GetDisplayName(string setName) => SeriesCodePattern().Replace(setName.Trim(), string.Empty);

    /// <summary>
    /// Many names repeat the number, with or without its zeros: "Charizard ex - 199/165", "Pikachu - 6/12" for 006/012,
    /// "Umbreon (H29)" for H29/H32 and "Lugia EX (134 Full Art)". The page shows the number once.
    /// </summary>
    internal static string RemoveNumber(string name, string number)
    {
        string position = Regex.Escape(number.Split('/')[0].TrimStart('0'));
        if (position.Length == 0)
        {
            return CollapseSpaces(name);
        }

        string cleaned = Regex.Replace(name, $@" - 0*{position}(/\w+)?(?=\s|$)| \(#?0*{position}(/\w+)?\)", string.Empty, RegexOptions.CultureInvariant);
        cleaned = Regex.Replace(cleaned, $@"\(#?0*{position}(/\w+)? ", "(", RegexOptions.CultureInvariant).Trim();
        return CollapseSpaces(cleaned.Length == 0 ? name : cleaned);
    }

    private static bool IsSealedProduct(JsonElement product, string name, TcgCsvOptions options) =>
        !CardFields.Any(field => GetExtendedText(product, field) is not null)
        && !options.ExcludedSealedProductWords.Any(word => name.Contains(word, StringComparison.OrdinalIgnoreCase));

    /// <summary>Some names hold two spaces in a row.</summary>
    private static string CollapseSpaces(string name) => string.Join(' ', name.Split(' ', StringSplitOptions.RemoveEmptyEntries));

    [GeneratedRegex(@"^(?:[A-Z]{2,4}[0-9]{0,2}: |(?:SM|XY) - )", RegexOptions.CultureInvariant)]
    private static partial Regex SeriesCodePattern();

    private static JsonElement ReadResults(JsonDocument document) =>
        document.RootElement.ValueKind == JsonValueKind.Object
        && document.RootElement.TryGetProperty("results", out JsonElement results)
        && results.ValueKind == JsonValueKind.Array
            ? results
            : throw new JsonException("The answer has no list of results.");

    private static string? GetExtendedText(JsonElement product, string name)
    {
        if (!product.TryGetProperty("extendedData", out JsonElement entries) || entries.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        foreach (JsonElement entry in entries.EnumerateArray())
        {
            if (GetText(entry, "name") is { } entryName
                && (entryName == name || entryName == name.Replace(" ", string.Empty, StringComparison.Ordinal)))
            {
                return GetText(entry, "value");
            }
        }

        return null;
    }

    private static string? GetText(JsonElement element, string property) =>
        element.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String && value.GetString() is { } text && !string.IsNullOrWhiteSpace(text)
            ? text.Trim()
            : null;

    /// <summary>The amount, or null when the source gives none.</summary>
    private static decimal? GetPrice(JsonElement row, string property) =>
        row.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.Number && value.TryGetDecimal(out decimal amount) && amount > 0
            ? amount
            : null;

    private static bool TryGetInt32(JsonElement element, string property, out int value)
    {
        value = 0;
        return element.TryGetProperty(property, out JsonElement found) && found.ValueKind == JsonValueKind.Number && found.TryGetInt32(out value);
    }
}

/// <summary>One set as the source lists it.</summary>
internal sealed record TcgCsvSet(int Identifier, string Name, DateOnly PublishedOn);
