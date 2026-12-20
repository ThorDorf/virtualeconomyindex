using System.Globalization;

namespace VirtualEconomyIndex.Ingestion.Connectors.Scryfall;

/// <summary>
/// Which printings of the bulk file become observations, and their names (task EXP-042 step 4, "Usable printing"). Pure.
/// </summary>
public static class ScryfallCardSelection
{
    /// <summary>The limit of <c>MarketplaceObservationValidator</c> on <c>MarketHashName</c>.</summary>
    public const int MaximumMarketHashNameLength = 255;

    private static readonly HashSet<string> ExcludedLayouts = new(StringComparer.Ordinal)
    {
        "token",
        "double_faced_token",
        "emblem",
        "art_series",
    };

    /// <summary>
    /// A staged line for a usable printing: English, paper, with a non-foil finish, not a token, emblem or art-series card,
    /// and with a non-null dollar price that is a non-negative number; otherwise null.
    /// </summary>
    public static ScryfallStagedLine? ToStagedLine(ScryfallCardLine card)
    {
        ArgumentNullException.ThrowIfNull(card);

        if (string.IsNullOrEmpty(card.Identifier)
            || string.IsNullOrWhiteSpace(card.Name)
            || string.IsNullOrEmpty(card.SetCode)
            || string.IsNullOrEmpty(card.CollectorNumber)
            || card.Language != "en"
            || card.Games is null || !card.Games.Contains("paper")
            || card.Finishes is null || !card.Finishes.Contains("nonfoil")
            || card.Layout is null || ExcludedLayouts.Contains(card.Layout)
            || card.Prices?.UnitedStatesDollars is not { } price
            || !decimal.TryParse(price, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _))
        {
            return null;
        }

        return new ScryfallStagedLine(card.Identifier, MarketHashNameFor(card.Name, card.SetCode, card.CollectorNumber), price);
    }

    /// <summary><c>&lt;name&gt; (&lt;set&gt; &lt;collector_number&gt;)</c>, cut to 255 characters without splitting a surrogate pair.</summary>
    public static string MarketHashNameFor(string name, string setCode, string collectorNumber)
    {
        string marketHashName = $"{name} ({setCode} {collectorNumber})";
        if (marketHashName.Length <= MaximumMarketHashNameLength)
        {
            return marketHashName;
        }

        int length = char.IsHighSurrogate(marketHashName[MaximumMarketHashNameLength - 1])
            ? MaximumMarketHashNameLength - 1
            : MaximumMarketHashNameLength;
        return marketHashName[..length];
    }
}
