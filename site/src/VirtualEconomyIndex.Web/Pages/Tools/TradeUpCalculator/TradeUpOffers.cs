using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Calculators.FloatRange;
using VirtualEconomyIndex.Domain.Calculators.TradeUpContract;
using VirtualEconomyIndex.Domain.Catalogue;
using ContractCalculator = VirtualEconomyIndex.Domain.Calculators.TradeUpContract.TradeUpCalculator;

namespace VirtualEconomyIndex.Web.Pages.Tools.TradeUpCalculator;

/// <summary>One skin the strip offers, with a float in the middle of its exterior.</summary>
/// <param name="Skin">The skin in the exterior that is offered.</param>
/// <param name="FloatValue">The float it goes in with.</param>
/// <param name="ReturnPercent">The average return of ten of them; null when a result has no price.</param>
/// <param name="IsConfirmed">Whether several marketplaces confirm the price of the skin and of every result.</param>
public sealed record TradeUpOffer(TradeUpContractInputReadModel Skin, decimal FloatValue, decimal? ReturnPercent, bool IsConfirmed)
{
    /// <summary>The skin as it stands in a link, without its count.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Compact => string.Create(CultureInfo.InvariantCulture, $"{Skin.ItemSlug}.{Skin.VariantSlug}:{FloatValue:0.0##}:");
}

/// <summary>What the page offers from one rarity.</summary>
/// <param name="Skins">One offer per skin, in the exterior that returns most.</param>
/// <param name="GoodMixes">The contracts that pay off at confirmed prices.</param>
public sealed record TradeUpOfferList(IReadOnlyList<TradeUpOffer> Skins, IReadOnlyList<TradeUpMix> GoodMixes)
{
    public static TradeUpOfferList Empty { get; } = new([], []);
}

/// <summary>Works out what ten of each skin of a rarity would return, and keeps the answer until prices change.</summary>
public sealed class TradeUpOffers(
    ITradeUpContractQuery contractQuery,
    IGameListQuery gameListQuery,
    ICachedQuery cachedQuery,
    IOptions<TradeUpCalculatorOptions> settings,
    TimeProvider timeProvider)
{
    private const int FloatDecimals = 3;
    private const string CacheKeyPrefix = "TradeUpOffers";

    /// <summary>The offers of a rarity; empty for an unknown game.</summary>
    public async Task<TradeUpOfferList> GetAsync(string gameSlug, string rarityName, bool isStatTrak, TradeUpOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        var games = await gameListQuery.GetAsync(cancellationToken);
        if (games.Games.FirstOrDefault(entry => string.Equals(entry.Slug, gameSlug, StringComparison.Ordinal)) is not { } game)
        {
            return TradeUpOfferList.Empty;
        }

        return await cachedQuery.GetOrCreateAsync<TradeUpOfferList>(
            $"{CacheKeyPrefix}:{gameSlug}:{rarityName}:{isStatTrak}:{options.ApplySteamFeeToOutcomes}",
            QueryCachePolicyNames.Tool,
            [CacheTags.Prices(game.GameIdentifier), CacheTags.Catalogue(game.GameIdentifier)],
            async token => await contractQuery.GetByRarityAsync(gameSlug, rarityName, isStatTrak, token) is { } skins
                ? Build(skins, isStatTrak, options, settings.Value, PriceCheck())
                : TradeUpOfferList.Empty,
            cancellationToken) ?? TradeUpOfferList.Empty;
    }

    /// <summary>The good contracts of the highest rarity that has any.</summary>
    public async Task<IReadOnlyList<TradeUpMix>> GetGoodMixesAsync(string gameSlug, TradeUpOptions options, CancellationToken cancellationToken)
    {
        foreach (var rarity in settings.Value.Rarities.Reverse())
        {
            if ((await GetAsync(gameSlug, rarity, isStatTrak: false, options, cancellationToken)).GoodMixes is { Count: > 0 } mixes)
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
        bool AreConfirmed(TradeUpResult result, IReadOnlyCollection<TradeUpContractInputReadModel> inputs) =>
            inputs.All(input => priceCheck.IsConfirmed(input.ReferencePrice, input.Evidence)) && priceCheck.IsConfirmed(result, skins.Candidates, isStatTrak);

        List<TradeUpOffer> offers = [.. skins.Inputs
            .Select(skin => Offer(skin, byCollection, options, AreConfirmed))
            .OfType<TradeUpOffer>()
            .GroupBy(offer => offer.Skin.ItemSlug, StringComparer.Ordinal)
            .Select(group => group.OrderByDescending(offer => offer.IsConfirmed).ThenByDescending(offer => offer.ReturnPercent ?? decimal.MinValue).First())];

        bool PaysOff(decimal? returnPercent) => returnPercent > 0m && returnPercent <= settings.MaximumOfferedReturnPercent;
        var gains = offers
            .Where(offer => offer.IsConfirmed && PaysOff(offer.ReturnPercent))
            .OrderByDescending(offer => offer.ReturnPercent)
            .DistinctBy(offer => offer.Skin.CollectionIdentifier)
            .ToList();
        if (gains.Count < settings.ExampleCounts.Count)
        {
            return new TradeUpOfferList(offers, []);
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

        return new TradeUpOfferList(offers, mixes);
    }

    private static TradeUpOffer? Offer(
        TradeUpContractInputReadModel skin,
        ILookup<string, TradeUpOutcomeCandidate> candidates,
        TradeUpOptions options,
        Func<TradeUpResult, IReadOnlyCollection<TradeUpContractInputReadModel>, bool> areConfirmed)
    {
        var interval = FloatRangeCalculator.GetIntervals(skin.MinimumFloat, skin.MaximumFloat).FirstOrDefault(interval => (int)interval.WearBand == (int)skin.Exterior);
        if (interval is null || TradeUpCalculatorModel.ToCents(skin.ReferencePrice) is not { } priceCents)
        {
            return null;
        }

        var floatValue = Math.Round((interval.LowerFloat + interval.UpperFloat) / 2m, FloatDecimals);
        if (floatValue < interval.LowerFloat || floatValue > interval.UpperFloat || ExteriorFloatBands.FromFloat(floatValue) != skin.Exterior)
        {
            return null;
        }

        var input = TradeUpCalculatorModel.ToInput(skin, floatValue, priceCents);
        var result = ContractCalculator.Calculate([.. Enumerable.Repeat(input, TradeUpValidator.RequiredInputCount)], [.. candidates[input.CollectionKey]], options);
        return new TradeUpOffer(skin, floatValue, result.ReturnOnInvestmentPercent, areConfirmed(result, [skin]));
    }
}
