using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>One choice of "Email me when": a condition with its window. <see cref="Key"/> is its value in forms and addresses.</summary>
public sealed record AlertChoice(string Key, AlertConditionType ConditionType, string? WindowKey = null)
{
    /// <summary>The choices in the order of the form.</summary>
    public static IReadOnlyList<AlertChoice> All { get; } =
    [
        new("price-falls-to", AlertConditionType.PriceBelow),
        new("price-rises-to", AlertConditionType.PriceAbove),
        new("falls-24-hours", AlertConditionType.ChangePercentBelow, AlertWindowKeys.Hours24),
        new("rises-24-hours", AlertConditionType.ChangePercentAbove, AlertWindowKeys.Hours24),
        new("falls-7-days", AlertConditionType.ChangePercentBelow, AlertWindowKeys.Days7),
        new("rises-7-days", AlertConditionType.ChangePercentAbove, AlertWindowKeys.Days7),
    ];

    public bool IsPercentage => AlertRule.IsPercentage(ConditionType);

    public static AlertChoice? Find(string? key) => All.FirstOrDefault(choice => choice.Key == key);

    public static AlertChoice? Find(AlertConditionType conditionType, string? windowKey) =>
        All.FirstOrDefault(choice => choice.ConditionType == conditionType && (!choice.IsPercentage || choice.WindowKey == windowKey));
}
