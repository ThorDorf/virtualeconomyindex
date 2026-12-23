using System.Globalization;

namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// The rule that chooses the pilot cards (EXP-043 step 1). Feed it every card object of the bulk file one at a time with
/// <see cref="Add"/>, then call <see cref="Select"/>. Candidates are English paper printings with a non-foil finish, a
/// United States dollar price, a popularity rank, a set that is not excluded, and a layout that is not a token,
/// double-faced token, emblem or art-series card. One printing per <c>oracle_id</c>: one
/// that is old enough to have past prices if there is any, the cheapest of those, then the newest
/// <c>released_at</c>, then the lower collector number. Cards whose cheapest printing costs less than the minimum are left
/// out. The rest are ordered by popularity rank, lowest first, and the first <see cref="PilotCardSelectionOptions.MaximumCards"/> are taken. The selector holds one printing per card, not the file.
/// </summary>
public sealed class PilotCardSelector(PilotCardSelectionOptions options)
{
    private const string EnglishLanguage = "en";

    private const string PaperGame = "paper";

    private const string NonFoilFinish = "nonfoil";

    private static readonly HashSet<string> ExcludedLayouts = new(StringComparer.Ordinal)
    {
        "token",
        "double_faced_token",
        "emblem",
        "art_series",
    };

    private readonly Dictionary<string, ScryfallCard> bestPrintingByOracleIdentifier = new(StringComparer.Ordinal);

    /// <summary>The number of cards that passed the candidate conditions and are the best printing so far.</summary>
    public int CandidateCount => bestPrintingByOracleIdentifier.Count;

    /// <summary>True when the printing meets every candidate condition (printing conditions, a price and a rank).</summary>
    public bool IsCandidate(ScryfallCard card)
    {
        ArgumentNullException.ThrowIfNull(card);

        return card.OracleIdentifier.Length > 0
            && string.Equals(card.Language, EnglishLanguage, StringComparison.Ordinal)
            && card.Games.Contains(PaperGame, StringComparer.Ordinal)
            && card.Finishes.Contains(NonFoilFinish, StringComparer.Ordinal)
            && !ExcludedLayouts.Contains(card.Layout)
            && !options.ExcludedSetTypes.Contains(card.SetType, StringComparer.Ordinal)
            && !options.ExcludedSetCodes.Contains(card.SetCode, StringComparer.Ordinal)
            && card.UnitedStatesDollarPrice is not null
            && card.PopularityRank is not null;
    }

    /// <summary>Considers one printing; a printing that is not a candidate is ignored.</summary>
    public void Add(ScryfallCard card)
    {
        ArgumentNullException.ThrowIfNull(card);

        if (!IsCandidate(card))
        {
            return;
        }

        if (!bestPrintingByOracleIdentifier.TryGetValue(card.OracleIdentifier, out var current) || IsBetterPrinting(card, current))
        {
            bestPrintingByOracleIdentifier[card.OracleIdentifier] = card;
        }
    }

    /// <summary>The chosen cards in popularity order.</summary>
    /// <exception cref="PilotCardSelectionException">Fewer cards than <see cref="PilotCardSelectionOptions.MinimumCards"/> were found.</exception>
    public IReadOnlyList<PilotCard> Select()
    {
        var selected = bestPrintingByOracleIdentifier.Values
            .Where(card => card.UnitedStatesDollarPrice >= options.MinimumPriceUnitedStatesDollars)
            .OrderBy(card => card.PopularityRank!.Value)
            .ThenBy(card => card.OracleIdentifier, StringComparer.Ordinal)
            .Take(options.MaximumCards)
            .Select(card => new PilotCard(
                card.ScryfallIdentifier,
                card.OracleIdentifier,
                card.Name,
                card.SetCode,
                card.SetName,
                card.CollectorNumber,
                card.Rarity,
                card.TypeLine,
                card.ManaCost,
                card.Colours,
                card.PopularityRank!.Value,
                card.TcgplayerProductIdentifier))
            .ToList();

        if (selected.Count < options.MinimumCards)
        {
            throw new PilotCardSelectionException(string.Create(
                CultureInfo.InvariantCulture,
                $"The selection rule found {selected.Count} cards; at least {options.MinimumCards} are required. Nothing was written."));
        }

        return selected;
    }

    /// <summary>A printing with a past wins, then the cheaper one, then the newer release; on equal dates the lower collector number (numeric part first, then text) wins.</summary>
    internal bool IsBetterPrinting(ScryfallCard candidate, ScryfallCard current)
    {
        var hasPast = HasPast(candidate);
        if (hasPast != HasPast(current))
        {
            return hasPast;
        }

        var byPrice = Nullable.Compare(candidate.UnitedStatesDollarPrice, current.UnitedStatesDollarPrice);
        if (byPrice != 0)
        {
            return byPrice < 0;
        }

        var byDate = Nullable.Compare(candidate.ReleasedOn, current.ReleasedOn);
        if (byDate != 0)
        {
            return byDate > 0;
        }

        return CompareCollectorNumbers(candidate.CollectorNumber, current.CollectorNumber) < 0;
    }

    private bool HasPast(ScryfallCard card) => card.ReleasedOn <= options.PreferredReleasedOnOrBefore;

    internal static int CompareCollectorNumbers(string left, string right)
    {
        var leftNumber = LeadingNumber(left);
        var rightNumber = LeadingNumber(right);

        // A collector number without a leading digit (for example ★12) sorts after the numbered ones.
        var byNumber = (leftNumber ?? int.MaxValue).CompareTo(rightNumber ?? int.MaxValue);
        return byNumber != 0 ? byNumber : string.CompareOrdinal(left, right);
    }

    private static int? LeadingNumber(string collectorNumber)
    {
        var length = 0;
        while (length < collectorNumber.Length && char.IsAsciiDigit(collectorNumber[length]))
        {
            length++;
        }

        return length > 0 && int.TryParse(collectorNumber.AsSpan(0, length), NumberStyles.None, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }
}
