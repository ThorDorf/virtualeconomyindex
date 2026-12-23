using System.Globalization;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Domain.Tests.Accounts;

public sealed class AlertRuleTests
{
    [Theory]
    [InlineData(AlertConditionType.PriceBelow, "25", "25.01", false)]
    [InlineData(AlertConditionType.PriceBelow, "25", "25", true)]
    [InlineData(AlertConditionType.PriceAbove, "25", "24.99", false)]
    [InlineData(AlertConditionType.PriceAbove, "25", "25", true)]
    [InlineData(AlertConditionType.ChangePercentBelow, "10", "-9.9", false)]
    [InlineData(AlertConditionType.ChangePercentBelow, "10", "-10", true)]
    [InlineData(AlertConditionType.ChangePercentBelow, "10", "12", false)]
    [InlineData(AlertConditionType.ChangePercentAbove, "10", "10", true)]
    [InlineData(AlertConditionType.ChangePercentAbove, "10", "-12", false)]
    public void AnAlertIsReachedAtItsThreshold(AlertConditionType conditionType, string threshold, string value, bool expected) =>
        Assert.Equal(expected, AlertRule.IsMet(conditionType, Number(threshold), Number(value)));

    [Theory]
    [InlineData(AlertConditionType.PriceBelow, "100", "101.99", false)]
    [InlineData(AlertConditionType.PriceBelow, "100", "102", true)]
    [InlineData(AlertConditionType.PriceAbove, "100", "98.01", false)]
    [InlineData(AlertConditionType.PriceAbove, "100", "98", true)]
    [InlineData(AlertConditionType.ChangePercentBelow, "10", "-8.1", false)]
    [InlineData(AlertConditionType.ChangePercentBelow, "10", "-8", true)]
    [InlineData(AlertConditionType.ChangePercentAbove, "1", "0.6", false)]
    [InlineData(AlertConditionType.ChangePercentAbove, "1", "0.5", true)]
    public void AnAlertIsReadyAgainOnlyAfterTheValueMovedBack(AlertConditionType conditionType, string threshold, string value, bool expected) =>
        Assert.Equal(expected, AlertRule.HasMovedBack(conditionType, Number(threshold), Number(value), 2m));

    private static decimal Number(string text) => decimal.Parse(text, CultureInfo.InvariantCulture);
}
