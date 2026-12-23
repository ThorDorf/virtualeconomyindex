using System.Globalization;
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
public sealed record TradeUpOffer(TradeUpContractInputReadModel Skin, decimal FloatValue, decimal? ReturnPercent)
{
    /// <summary>The skin as it stands in a link, without its count.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string Compact => string.Create(CultureInfo.InvariantCulture, $"{Skin.ItemSlug}.{Skin.VariantSlug}:{FloatValue:0.0##}:");
}

/// <summary>Works out what ten of each skin of a rarity would return, and keeps the answer until prices change.</summary>
public sealed class TradeUpOffers(ITradeUpContractQuery contractQuery, IGameListQuery gameListQuery, ICachedQuery cachedQuery)
{
    private const int FloatDecimals = 3;
    private const string CacheKeyPrefix = "TradeUpOffers";

    /// <summary>One offer per skin, in the exterior that returns most; empty for an unknown game.</summary>
    public async Task<IReadOnlyList<TradeUpOffer>> GetAsync(string gameSlug, string rarityName, bool isStatTrak, TradeUpOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(options);
        var games = await gameListQuery.GetAsync(cancellationToken);
        if (games.Games.FirstOrDefault(entry => string.Equals(entry.Slug, gameSlug, StringComparison.Ordinal)) is not { } game)
        {
            return [];
        }

        return await cachedQuery.GetOrCreateAsync<IReadOnlyList<TradeUpOffer>>(
            $"{CacheKeyPrefix}:{gameSlug}:{rarityName}:{isStatTrak}:{options.ApplySteamFeeToOutcomes}",
            QueryCachePolicyNames.Tool,
            [CacheTags.Prices(game.GameIdentifier), CacheTags.Catalogue(game.GameIdentifier)],
            async token => await contractQuery.GetByRarityAsync(gameSlug, rarityName, isStatTrak, token) is { } skins
                ? Build(skins, TradeUpCalculatorModel.ToCandidates(skins, isStatTrak), options)
                : [],
            cancellationToken) ?? [];
    }

    internal static IReadOnlyList<TradeUpOffer> Build(TradeUpContractReadModel skins, IReadOnlyCollection<TradeUpOutcomeCandidate> candidates, TradeUpOptions options)
    {
        var byCollection = candidates.ToLookup(candidate => candidate.CollectionKey, StringComparer.Ordinal);
        return [.. skins.Inputs
            .Select(skin => Offer(skin, byCollection, options))
            .OfType<TradeUpOffer>()
            .GroupBy(offer => offer.Skin.ItemSlug, StringComparer.Ordinal)
            .Select(group => group.MaxBy(offer => offer.ReturnPercent ?? decimal.MinValue)!)];
    }

    private static TradeUpOffer? Offer(TradeUpContractInputReadModel skin, ILookup<string, TradeUpOutcomeCandidate> candidates, TradeUpOptions options)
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
        return new TradeUpOffer(skin, floatValue, result.ReturnOnInvestmentPercent);
    }
}
