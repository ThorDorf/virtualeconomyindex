using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Worker.Jobs.Alerts.AlertEvaluationJob;

/// <summary>
/// Which value an alert watches (tasks ACC-023 and ACC-024). <see cref="AlertRule"/> decides what that value means.
/// </summary>
internal static class AlertObservation
{
    /// <summary>The value the alert watches, or null when there is no current one: the alert then stays as it is.</summary>
    public static decimal? Observe(Alert alert, AlertMarketState market) => alert.ConditionType switch
    {
        // A change without a current price is the change of an old price.
        _ when market.ReferencePrice is null && alert.PriceBasis == AlertPriceBasis.ReferencePrice => null,
        AlertConditionType.PriceAbove or AlertConditionType.PriceBelow => alert.PriceBasis == AlertPriceBasis.LowestAsk
            ? market.LowestAsk(alert.MarketplaceIdentifier)?.Price
            : market.ReferencePrice,
        AlertConditionType.ChangePercentAbove or AlertConditionType.ChangePercentBelow => alert.WindowKey == AlertWindowKeys.Days7
            ? market.ChangePercent7Days
            : market.ChangePercent24Hours,
        _ => null,
    };
}
