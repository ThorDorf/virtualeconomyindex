namespace VirtualEconomyIndex.Worker.Jobs.MoversJob;

/// <summary>The filters that apply to one game: its own ones, and the shared ones for the rest.</summary>
public sealed record MoversRules(decimal MinimumPrice, int MinimumMarketplaces, int MinimumLiquidityScore, decimal? MinimumDailyTradedValue = null, MoversSteadyPriceOptions? SteadyPrices = null, int? MinimumTradedDays = null, int? MaximumChangePercent = null, int? ConfirmedByOffersAbovePercent = null)
{
    /// <summary>Returns these shared rules with the ones that <paramref name="games"/> gives <paramref name="gameSlug"/> in their place.</summary>
    public MoversRules For(string gameSlug, IReadOnlyDictionary<string, MoversGameOptions> games)
    {
        ArgumentNullException.ThrowIfNull(games);
        return games.TryGetValue(gameSlug, out var own)
            ? new MoversRules(own.MinimumPrice ?? MinimumPrice, own.MinimumMarketplaces ?? MinimumMarketplaces, own.MinimumLiquidityScore ?? MinimumLiquidityScore, own.MinimumDailyTradedValue, own.SteadyPrices, own.MinimumTradedDays, own.MaximumChangePercent, own.ConfirmedByOffersAbovePercent)
            : this;
    }
}
