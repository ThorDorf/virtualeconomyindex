namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>When an alert is reached and when it may fire again, as pure functions. Pages and the evaluation job share them.</summary>
public static class AlertRule
{
    /// <summary>True for the conditions whose threshold is a percentage instead of a price.</summary>
    public static bool IsPercentage(AlertConditionType conditionType) =>
        conditionType is AlertConditionType.ChangePercentAbove or AlertConditionType.ChangePercentBelow;

    /// <summary>True when <paramref name="value"/> has reached the threshold. A fall of 10 percent is the threshold 10 and the value -10.</summary>
    public static bool IsMet(AlertConditionType conditionType, decimal threshold, decimal value) => conditionType switch
    {
        AlertConditionType.PriceAbove or AlertConditionType.ChangePercentAbove => value >= threshold,
        AlertConditionType.PriceBelow => value <= threshold,
        AlertConditionType.ChangePercentBelow => value <= -threshold,
        _ => false,
    };

    /// <summary>
    /// True when the value is far enough back on the other side: <paramref name="rearmPercent"/> percent of a price, or as many
    /// percentage points of a change, but at most half of a small change.
    /// </summary>
    public static bool HasMovedBack(AlertConditionType conditionType, decimal threshold, decimal value, decimal rearmPercent) => conditionType switch
    {
        AlertConditionType.PriceAbove => value <= threshold * (1m - (rearmPercent / 100m)),
        AlertConditionType.PriceBelow => value >= threshold * (1m + (rearmPercent / 100m)),
        AlertConditionType.ChangePercentAbove => value <= threshold - Math.Min(rearmPercent, threshold / 2m),
        AlertConditionType.ChangePercentBelow => value >= -threshold + Math.Min(rearmPercent, threshold / 2m),
        _ => false,
    };
}
