using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob.Evidence;

/// <summary>
/// Keeps prices off the site that a player would laugh at, after the outlier rule of the reference price.
/// <list type="number">
/// <item>One offer is no evidence for a very high price: anyone can ask 100,000 dollars for a sticker. Above the limit of the game a
/// price needs a buy order or sales near it, or different offers on several marketplaces: two for an item without sales, three for one
/// that sold for much less. Without them the variant has no price.</item>
/// <item>A jump that only one marketplace shows waits for a second reading. Until then the last good price stays.</item>
/// </list>
/// </summary>
public sealed class PriceEvidenceFilter(IPriceEvidenceStore store, IOptions<PriceEvidenceOptions> options)
{
    /// <summary>The rows of <paramref name="rows"/> to write; a row that is left out keeps what is stored.</summary>
    /// <param name="rows">The new prices of a batch, in ascending order of the variant.</param>
    /// <param name="asksByVariant">The asks they were calculated from.</param>
    /// <param name="cancellationToken">Stops the reads.</param>
    public async Task<IReadOnlyList<ReferencePriceRow>> FilterAsync(
        IReadOnlyList<ReferencePriceRow> rows,
        ILookup<int, ReferencePriceAskRow> asksByVariant,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(asksByVariant);
        if (rows.Count == 0)
        {
            return rows;
        }

        var settings = options.Value;
        var variants = await store.ReadVariantsAsync(rows[0].VariantIdentifier, rows[^1].VariantIdentifier, cancellationToken).ConfigureAwait(false);
        var doubtful = rows
            .Where(row => variants.TryGetValue(row.VariantIdentifier, out var variant)
                && IsDoubtful(row, variant, asksByVariant[row.VariantIdentifier], settings))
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
            .Select(row => row.VariantIdentifier)
            .ToHashSet();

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
    /// The offers behind the price. Some sellers list one item on several marketplaces, so single offers at the same price count once.
    /// </summary>
    internal static int CountOffers(ReferencePriceRow row, IEnumerable<ReferencePriceAskRow> asks)
    {
        var counted = asks.Where(ask => ask.LowestPrice >= row.LowestPrice && ask.LowestPrice <= row.HighestPrice).ToList();
        var single = counted.Where(ask => ask.Quantity == 1).ToList();
        return counted.Count - single.Count + single.Select(ask => ask.LowestPrice).Distinct().Count();
    }

    internal static bool IsJump(decimal fromPrice, decimal toPrice, decimal jumpPercent) =>
        fromPrice > 0m && Math.Abs((toPrice / fromPrice) - 1m) * 100m > jumpPercent;

    /// <summary>Whether the price is above the limit of the game and nobody offers to buy near it.</summary>
    private static bool IsDoubtful(ReferencePriceRow row, PriceEvidenceVariant variant, IEnumerable<ReferencePriceAskRow> asks, PriceEvidenceOptions settings) =>
        row.Price is { } price
        && settings.Games.TryGetValue(variant.GameSlug, out var game)
        && price > game.EvidenceNeededAbove
        && !asks.Any(ask => ask.HighestBuyOrderPrice * settings.EvidenceFactor >= price);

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

        var sale = averageSale
            ?? (variant.MarketHashName is { } name && game.KnownSales.TryGetValue(name, out var known) ? known.Price : null);
        return sale is { } soldFor
            ? row.Price <= soldFor * settings.EvidenceFactor
            : offerCount > 1;
    }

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
