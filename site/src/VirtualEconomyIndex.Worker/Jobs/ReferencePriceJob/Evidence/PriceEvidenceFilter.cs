using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

/// <summary>
/// Keeps prices off the site that a player would laugh at, after the outlier rule of the reference price.
/// <list type="number">
/// <item>One offer is no evidence for a very high price: anyone can ask 100,000 dollars for a sticker. Above the limit of the game a
/// price needs a buy order or sales near it, or different offers on several marketplaces: two for an item without sales, three for one
/// that sold for much less. Without them the variant has no price.</item>
/// <item>Sales that several people paid outweigh fewer than three sellers who ask a multiple of them, at any price.</item>
/// <item>Where the game says so, the only copy of the only seller is no price, and neither is what the only seller left asks after a
/// cheaper offer was sold. Marketplaces on which bots offer the same item count as one seller.</item>
/// <item>Items that differ only in colour cost about the same. What one or two sellers ask far above the other colours is no price.</item>
/// <item>A jump that only one marketplace shows waits for a second reading. Until then the last good price stays.</item>
/// </list>
/// </summary>
public sealed class PriceEvidenceFilter(IPriceEvidenceStore store, IOptions<PriceEvidenceOptions> options, IOptions<ReferencePriceJobOptions> jobOptions)
{
    /// <summary>The rows of <paramref name="rows"/> to write; a row that is left out keeps what is stored.</summary>
    /// <param name="rows">The new prices of a batch, in ascending order of the variant.</param>
    /// <param name="asksByVariant">The asks they were calculated from.</param>
    /// <param name="previousCloses">The last daily closes by variant.</param>
    /// <param name="cancellationToken">Stops the reads.</param>
    public async Task<IReadOnlyList<ReferencePriceRow>> FilterAsync(
        IReadOnlyList<ReferencePriceRow> rows,
        ILookup<int, ReferencePriceAskRow> asksByVariant,
        IReadOnlyDictionary<int, decimal> previousCloses,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(asksByVariant);
        ArgumentNullException.ThrowIfNull(previousCloses);
        if (rows.Count == 0)
        {
            return rows;
        }

        var settings = options.Value;
        var variants = await store.ReadVariantsAsync(rows[0].VariantIdentifier, rows[^1].VariantIdentifier, cancellationToken).ConfigureAwait(false);
        var medianSales = await store.ReadMedianSalesAsync(rows[0].VariantIdentifier, rows[^1].VariantIdentifier, settings.MinimumSales, cancellationToken).ConfigureAwait(false);
        decimal? MedianSale(ReferencePriceRow row) => medianSales.TryGetValue(row.VariantIdentifier, out var median) ? median : null;
        decimal? PreviousClose(ReferencePriceRow row) => previousCloses.TryGetValue(row.VariantIdentifier, out var close) ? close : null;
        var doubtful = rows
            .Where(row => variants.TryGetValue(row.VariantIdentifier, out var variant)
                && IsDoubtful(row, variant, asksByVariant[row.VariantIdentifier], PreviousClose(row), settings)
                && !(MedianSale(row) * settings.EvidenceFactor >= row.Price))
            .ToList();
        var sales = doubtful.Count == 0
            ? new Dictionary<int, decimal>()
            : await store
                .ReadAverageSalesAsync(
                    [.. doubtful.Select(row => row.VariantIdentifier)],
                    DateOnly.FromDateTime(doubtful[0].CalculatedAtUtc).AddDays(-settings.SalesDays),
                    cancellationToken)
                .ConfigureAwait(false);
        var withoutEvidence = doubtful
            .Where(row => !HasEvidence(
                row,
                variants[row.VariantIdentifier],
                asksByVariant[row.VariantIdentifier],
                sales.TryGetValue(row.VariantIdentifier, out var average) ? average : null,
                settings))
            .Concat(rows.Where(row => variants.TryGetValue(row.VariantIdentifier, out var variant)
                && IsContradicted(row, variant, asksByVariant[row.VariantIdentifier], MedianSale(row), settings)))
            .Select(row => row.VariantIdentifier)
            .ToHashSet();
        withoutEvidence.UnionWith(await FarAboveSimilarItemsAsync(rows, variants, asksByVariant, MedianSale, settings, cancellationToken).ConfigureAwait(false));

        var kept = new List<ReferencePriceRow>(rows.Count);
        foreach (var row in rows)
        {
            if (withoutEvidence.Contains(row.VariantIdentifier))
            {
                kept.Add(WithoutPrice(row));
            }
            else if (!variants.TryGetValue(row.VariantIdentifier, out var variant)
                || !await IsUnconfirmedJumpAsync(row, variant, asksByVariant[row.VariantIdentifier], settings, cancellationToken).ConfigureAwait(false))
            {
                kept.Add(row);
            }
        }

        return kept;
    }

    /// <summary>
    /// The sellers behind the price. Some list one item on several marketplaces: those with shared offers count once, and so do single
    /// offers at the same price.
    /// </summary>
    internal static int CountOffers(ReferencePriceRow row, IEnumerable<ReferencePriceAskRow> asks)
    {
        var counted = CountedAsks(row, asks).ToList();
        if (counted.Any(ask => ask.IsSharedOffer))
        {
            var shared = counted.Where(ask => ask.IsSharedOffer).MinBy(ask => ask.LowestPrice)!;
            counted = [.. counted.Where(ask => !ask.IsSharedOffer), shared];
        }

        var single = counted.Where(ask => ask.Quantity == 1).ToList();
        return counted.Count - single.Count + single.Select(ask => ask.LowestPrice).Distinct().Count();
    }

    internal static bool IsJump(decimal fromPrice, decimal toPrice, decimal jumpPercent) =>
        fromPrice > 0m && Math.Abs((toPrice / fromPrice) - 1m) * 100m > jumpPercent;

    private static IEnumerable<ReferencePriceAskRow> CountedAsks(ReferencePriceRow row, IEnumerable<ReferencePriceAskRow> asks) =>
        asks.Where(ask => ask.LowestPrice >= row.LowestPrice && ask.LowestPrice <= row.HighestPrice);

    /// <summary>Whether the sales speak against the price and fewer sellers ask it than would outweigh them.</summary>
    private static bool IsContradicted(
        ReferencePriceRow row,
        PriceEvidenceVariant variant,
        IEnumerable<ReferencePriceAskRow> asks,
        decimal? medianSale,
        PriceEvidenceOptions settings) =>
        row.Price >= settings.JumpMinimumPrice
        && settings.Games.TryGetValue(variant.GameSlug, out var game)
        && row.Price > (medianSale ?? KnownSale(variant, game)) * settings.EvidenceFactor
        && game.MarketplacesAreEvidence
        && !HasBuyOrderNear(row, asks, settings)
        && CountOffers(row, asks) < settings.OffersOutweighSales;

    /// <summary>
    /// Whether nobody offers to buy near the price, and it is above the limit of the game or only one seller stands behind it: with a single
    /// copy, or far above the last close because the cheaper offers are sold.
    /// </summary>
    private static bool IsDoubtful(
        ReferencePriceRow row,
        PriceEvidenceVariant variant,
        IEnumerable<ReferencePriceAskRow> asks,
        decimal? previousClose,
        PriceEvidenceOptions settings) =>
        row.Price is { } price
        && settings.Games.TryGetValue(variant.GameSlug, out var game)
        && (price > game.EvidenceNeededAbove || (game.OnlySellerNeedsEvidence
            && price >= settings.JumpMinimumPrice
            && CountOffers(row, asks) == 1
            && (CountedAsks(row, asks).All(ask => ask.Quantity == 1) || price > previousClose * settings.OnlySellerMaximumRise)))
        && !HasBuyOrderNear(row, asks, settings);

    private static decimal? KnownSale(PriceEvidenceVariant variant, PriceEvidenceGameOptions game) =>
        variant.MarketHashName is { } name && game.KnownSales.TryGetValue(name, out var known) ? known.Price : null;

    private static bool HasBuyOrderNear(ReferencePriceRow row, IEnumerable<ReferencePriceAskRow> asks, PriceEvidenceOptions settings) =>
        asks.Any(ask => ask.HighestBuyOrderPrice * settings.EvidenceFactor >= row.Price);

    /// <summary>
    /// Sales outweigh two offers: what two sellers ask for an item that sells for a hundredth of it is still no price. In a game where
    /// offers are evidence, more of them outweigh the sales.
    /// </summary>
    private static bool HasEvidence(
        ReferencePriceRow row,
        PriceEvidenceVariant variant,
        IEnumerable<ReferencePriceAskRow> asks,
        decimal? averageSale,
        PriceEvidenceOptions settings)
    {
        var game = settings.Games[variant.GameSlug];
        var offerCount = game.MarketplacesAreEvidence ? CountOffers(row, asks) : 0;
        if (offerCount >= settings.OffersOutweighSales)
        {
            return true;
        }

        var sale = averageSale ?? KnownSale(variant, game);
        return sale is { } soldFor
            ? row.Price <= soldFor * settings.EvidenceFactor
            : offerCount > 1;
    }

    /// <summary>
    /// The variants priced far above the others of their group. The group is compared by its cheapest asks, not by our prices, so that a price
    /// taken away here does not change the comparison of the next run.
    /// </summary>
    private async Task<IReadOnlyCollection<int>> FarAboveSimilarItemsAsync(
        IReadOnlyList<ReferencePriceRow> rows,
        IReadOnlyDictionary<int, PriceEvidenceVariant> variants,
        ILookup<int, ReferencePriceAskRow> asksByVariant,
        Func<ReferencePriceRow, decimal?> medianSale,
        PriceEvidenceOptions settings,
        CancellationToken cancellationToken)
    {
        var found = new List<int>();
        foreach (var (gameSlug, game) in settings.Games)
        {
            foreach (var (nameStart, similar) in game.SimilarItems)
            {
                var candidates = rows
                    .Where(row => row.Price >= similar.MinimumPrice
                        && variants.TryGetValue(row.VariantIdentifier, out var variant)
                        && variant.GameSlug == gameSlug
                        && variant.MarketHashName?.StartsWith(nameStart, StringComparison.Ordinal) == true
                        && CountOffers(row, asksByVariant[row.VariantIdentifier]) < settings.OffersOutweighSales
                        && !HasBuyOrderNear(row, asksByVariant[row.VariantIdentifier], settings)
                        && !((medianSale(row) ?? KnownSale(variant, game)) * settings.EvidenceFactor >= row.Price))
                    .ToList();
                if (candidates.Count == 0)
                {
                    continue;
                }

                var oldestSeenAtUtc = candidates[0].CalculatedAtUtc.AddMinutes(-jobOptions.Value.MaximumAgeMinutes);
                var groups = (await store.ReadCheapestAsksAsync(gameSlug, nameStart, oldestSeenAtUtc, cancellationToken).ConfigureAwait(false))
                    .ToLookup(ask => GroupName(ask.Key));
                foreach (var row in candidates)
                {
                    var name = variants[row.VariantIdentifier].MarketHashName!;
                    var others = groups[GroupName(name)].Where(ask => ask.Key != name).Select(ask => ask.Value).Order().ToList();
                    if (others.Count >= similar.MinimumOthers && row.Price > others[others.Count / 2] * similar.MaximumFactor)
                    {
                        found.Add(row.VariantIdentifier);
                    }
                }
            }
        }

        return found;
    }

    /// <summary>The name without the words between the last brackets: "Sealed Graffiti | Rly (Blood Red)" and "(Princess Pink)" are one group.</summary>
    private static string GroupName(string marketHashName) =>
        marketHashName.LastIndexOf(" (", StringComparison.Ordinal) is > 0 and var end ? marketHashName[..end] : marketHashName;

    private static ReferencePriceRow WithoutPrice(ReferencePriceRow row) => row with
    {
        Price = null,
        LowestPrice = null,
        HighestPrice = null,
        LowestMarketplaceIdentifier = null,
        MarketplaceCount = 0,
        SpreadPercent = null,
        TotalQuantity = 0,
        ListedValue = 0m,
    };

    private async Task<bool> IsUnconfirmedJumpAsync(
        ReferencePriceRow row,
        PriceEvidenceVariant variant,
        IEnumerable<ReferencePriceAskRow> asks,
        PriceEvidenceOptions settings,
        CancellationToken cancellationToken)
    {
        if (row.Price is not { } price
            || variant.StoredPrice is not { } stored
            || Math.Max(price, stored) < settings.JumpMinimumPrice
            || !IsJump(stored, price, settings.JumpPercent)
            || CountOffers(row, asks) > 1)
        {
            return false;
        }

        var ask = asks.First(candidate => candidate.MarketplaceIdentifier == row.LowestMarketplaceIdentifier);
        var earlier = await store
            .ReadAskAtAsync(row.VariantIdentifier, ask.MarketplaceIdentifier, ask.LastSeenAtUtc.AddMinutes(-settings.ConfirmAfterMinutes), cancellationToken)
            .ConfigureAwait(false);
        return earlier is not { } earlierPrice || IsJump(earlierPrice, price, settings.JumpPercent);
    }
}
