using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using ContractCalculator = VirtualEconomyIndex.Domain.Calculators.TradeUpContract.TradeUpCalculator;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>One skin the strip offers, with a float in the middle of its exterior.</summary>
/// <param name="Skin">The skin in the exterior that is offered.</param>
/// <param name="FloatValue">The float it goes in with.</param>
/// <param name="InputCount">How many of it fill a contract.</param>
/// <param name="CostCents">What a full contract costs.</param>
/// <param name="ExpectedValueCents">What its result is worth on average after the fee; null when a result has no price.</param>
/// <param name="ReturnPercent">The average return of a full contract; null when a result has no price.</param>
/// <param name="ChancePercent">The chance that the result is worth more than the contract cost; null when a result has no price.</param>
/// <param name="Best">The most valuable result at this float; null when a result has no price.</param>
/// <param name="IsConfirmed">Whether several marketplaces confirm the price of the skin and of every result.</param>
public sealed record TradeUpOffer(TradeUpContractInputReadModel Skin, decimal FloatValue, int InputCount, long CostCents, long? ExpectedValueCents, decimal? ReturnPercent, decimal? ChancePercent, TradeUpOfferResult? Best, bool IsConfirmed)
{
    /// <summary>The skin as it stands in a link, without its count.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Compact => string.Create(CultureInfo.InvariantCulture, $"{Skin.ItemSlug}.{Skin.VariantSlug}:{FloatValue:0.0##}:");
}

/// <summary>What the page offers from one rarity.</summary>
/// <param name="Skins">One offer per skin, in the exterior that returns most.</param>
/// <param name="Results">Everything that can come out, by collection.</param>
/// <param name="GoodMixes">The contracts that pay off at confirmed prices.</param>
public sealed record TradeUpOfferList(IReadOnlyList<TradeUpOffer> Skins, IReadOnlyDictionary<int, IReadOnlyList<TradeUpOfferResult>> Results, IReadOnlyList<TradeUpMix> GoodMixes)
{
    public static TradeUpOfferList Empty { get; } = new([], new Dictionary<int, IReadOnlyList<TradeUpOfferResult>>(), []);

    /// <summary>What can come out of a contract full of this skin, the most valuable first.</summary>
    public IReadOnlyList<TradeUpOfferResult> ResultsOf(TradeUpOffer offer) => Results.GetValueOrDefault(offer.Skin.CollectionIdentifier) ?? [];
}

/// <summary>One thing that can come out of the skins of a collection.</summary>
/// <param name="Name">The item name.</param>
/// <param name="ImageKey">Its picture.</param>
public sealed record TradeUpOfferResult(string Name, string? ImageKey);

/// <summary>Works out what a contract full of each skin of a rarity would return, and keeps the answer until prices change.</summary>
public sealed class TradeUpOffers(
    ITradeUpContractQuery contractQuery,
    IGameListQuery gameListQuery,
    ICachedQuery cachedQuery,
    IOptions<TradeUpCalculatorOptions> settings,
    IOptions<SteamMarketFeeOptions> steamFee,
    TimeProvider timeProvider)
{
    private const int FloatDecimals = 3;
    private const string CacheKeyPrefix = "TradeUpOffers";

    /// <summary>The offers of a rarity; empty for an unknown game.</summary>
    public async Task<TradeUpOfferList> GetAsync(string gameSlug, string rarityName, TradeUpInputKind kind, TradeUpSale sale, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(sale);
        var options = sale.ToOptions(InputCountOf(rarityName), settings.Value, steamFee.Value);
        var games = await gameListQuery.GetAsync(cancellationToken);
        if (games.Games.FirstOrDefault(entry => string.Equals(entry.Slug, gameSlug, StringComparison.Ordinal)) is not { } game)
        {
            return TradeUpOfferList.Empty;
        }

        return await cachedQuery.GetOrCreateAsync<TradeUpOfferList>(
            $"{CacheKeyPrefix}:{gameSlug}:{rarityName}:{kind}:{sale.Key}",
            QueryCachePolicyNames.Tool,
            [CacheTags.Prices(game.GameIdentifier), CacheTags.Catalogue(game.GameIdentifier)],
            async token => await contractQuery.GetByRarityAsync(gameSlug, rarityName, kind, token) is { } skins
                ? Build(skins, kind == TradeUpInputKind.StatTrak, options, settings.Value, PriceCheck())
                : TradeUpOfferList.Empty,
            cancellationToken) ?? TradeUpOfferList.Empty;
    }

    /// <summary>How many skins of a rarity a contract takes.</summary>
    public static int InputCountOf(string rarityName) =>
        rarityName == ITradeUpContractQuery.CovertRarityName ? TradeUpValidator.CovertInputCount : TradeUpValidator.InputCount;

    /// <summary>The good contracts of the highest rarity that has any.</summary>
    public async Task<IReadOnlyList<TradeUpMix>> GetGoodMixesAsync(string gameSlug, TradeUpSale sale, CancellationToken cancellationToken)
    {
        foreach (var rarity in settings.Value.Rarities.Reverse().Where(rarity => rarity != ITradeUpContractQuery.CovertRarityName))
        {
            if ((await GetAsync(gameSlug, rarity, TradeUpInputKind.Normal, sale, cancellationToken)).GoodMixes is { Count: > 0 } mixes)
            {
                return mixes;
            }
        }

        return [];
    }

    /// <summary>The configured demands on a price behind a recommended contract, as of now.</summary>
    public TradeUpPriceCheck PriceCheck() => new(
        settings.Value.MinimumMarketplaces,
        settings.Value.MaximumPriceSpreadPercent,
        timeProvider.GetUtcNow().UtcDateTime.AddHours(-settings.Value.MaximumPriceAgeHours));

    internal static TradeUpOfferList Build(TradeUpContractReadModel skins, bool isStatTrak, TradeUpOptions options, TradeUpCalculatorOptions settings, TradeUpPriceCheck priceCheck)
    {
        var byCollection = TradeUpCalculatorModel.ToCandidates(skins, isStatTrak).ToLookup(candidate => candidate.CollectionKey, StringComparer.Ordinal);
        var bySlug = skins.Candidates.ToLookup(candidate => candidate.ItemSlug, StringComparer.Ordinal);
        bool AreConfirmed(TradeUpResult result, IReadOnlyCollection<TradeUpContractInputReadModel> inputs) =>
            inputs.All(input => priceCheck.IsConfirmed(input.ReferencePrice, input.Evidence)) && priceCheck.IsConfirmed(result, skins.Candidates, isStatTrak);

        List<TradeUpOffer> offers = [.. skins.Inputs
            .Select(skin => Offer(skin, byCollection, bySlug, options, AreConfirmed))
            .OfType<TradeUpOffer>()
            .GroupBy(offer => offer.Skin.ItemSlug, StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(offer => offer.IsConfirmed).ThenByDescending(offer => offer.ReturnPercent ?? decimal.MinValue).First())];

        // A knife costs far more than any skin of its contract, so the price of the best exterior orders the results well enough.
        var results = skins.Candidates
            .Where(candidate => candidate.Variants.Any(variant => variant.IsStatTrak == isStatTrak))
            .GroupBy(candidate => candidate.CollectionIdentifier)
            .ToDictionary(
                group => group.Key,
                IReadOnlyList<TradeUpOfferResult> (group) => [.. group
                    .OrderByDescending(candidate => candidate.Variants.Where(variant => variant.IsStatTrak == isStatTrak).Max(variant => variant.ReferencePrice?.Amount))
                    .Select(candidate => new TradeUpOfferResult(candidate.ItemName, candidate.ImageSourceUrl))]);

        // The mixes of the examples are counted for ten.
        if (options.RequiredInputCount != settings.ExampleCounts.Sum())
        {
            return new TradeUpOfferList(offers, results, []);
        }

        bool PaysOff(decimal? returnPercent) => returnPercent > 0m && returnPercent <= settings.MaximumOfferedReturnPercent;
        var gains = offers
            .Where(offer => offer.IsConfirmed && PaysOff(offer.ReturnPercent))
            .OrderByDescending(offer => offer.ReturnPercent)
            .DistinctBy(offer => offer.Skin.CollectionIdentifier)
            .ToList();
        if (gains.Count < settings.ExampleCounts.Count)
        {
            return new TradeUpOfferList(offers, results, []);
        }

        // Other floats move the exterior of a result, so a mix is worked out again even though each of its skins pays off.
        var mixes = new List<TradeUpMix>();
        for (var start = 0; start < gains.Count; start++)
        {
            List<TradeUpMixPart> parts = [.. settings.ExampleCounts.Select((count, index) => new TradeUpMixPart(gains[(start + index) % gains.Count], count))];
            var inputs = parts
                .SelectMany(part => Enumerable.Repeat(
                    TradeUpCalculatorModel.ToInput(part.Offer.Skin, part.Offer.FloatValue, TradeUpCalculatorModel.ToCents(part.Offer.Skin.ReferencePrice)!.Value),
                    part.Count))
                .ToList();
            var result = ContractCalculator.Calculate(inputs, [.. inputs.Select(input => input.CollectionKey).Distinct().SelectMany(key => byCollection[key])], options);
            if (result.ReturnOnInvestmentPercent is { } returnPercent && PaysOff(returnPercent) && AreConfirmed(result, [.. parts.Select(part => part.Offer.Skin)]))
            {
                mixes.Add(new TradeUpMix(parts, returnPercent));
            }
        }

        return new TradeUpOfferList(offers, results, mixes);
    }

    private static TradeUpOffer? Offer(
        TradeUpContractInputReadModel skin,
        ILookup<string, TradeUpOutcomeCandidate> candidates,
        ILookup<string, TradeUpContractCandidateReadModel> images,
        TradeUpOptions options,
        Func<TradeUpResult, IReadOnlyCollection<TradeUpContractInputReadModel>, bool> areConfirmed)
    {
        var interval = FloatRangeCalculator.GetIntervals(skin.MinimumFloat, skin.MaximumFloat).FirstOrDefault(interval => (int)interval.WearBand == (int)skin.Exterior);
        if (interval is null || TradeUpCalculatorModel.ToCents(skin.ReferencePrice) is not { } priceCents
            || !candidates.Contains(TradeUpCalculatorModel.CollectionKey(skin.CollectionIdentifier)))
        {
            return null;
        }

        var floatValue = Math.Round((interval.LowerFloat + interval.UpperFloat) / 2m, FloatDecimals);
        if (floatValue < interval.LowerFloat || floatValue > interval.UpperFloat || ExteriorFloatBands.FromFloat(floatValue) != skin.Exterior)
        {
            return null;
        }

        var input = TradeUpCalculatorModel.ToInput(skin, floatValue, priceCents);
        var result = ContractCalculator.Calculate([.. Enumerable.Repeat(input, options.RequiredInputCount)], [.. candidates[input.CollectionKey]], options);
        return new TradeUpOffer(
            skin,
            floatValue,
            options.RequiredInputCount,
            result.CostCents,
            result.ExpectedValueCents,
            result.ReturnOnInvestmentPercent,
            result.ChanceOfProfitPercent,
            result.UnpricedOutcomeCount == 0 && images[result.Outcomes.MaxBy(outcome => outcome.PriceCents)!.ItemKey].FirstOrDefault() is { } best
                ? new TradeUpOfferResult(best.ItemName, best.ImageSourceUrl)
                : null,
            areConfirmed(result, [skin]));
    }
}
