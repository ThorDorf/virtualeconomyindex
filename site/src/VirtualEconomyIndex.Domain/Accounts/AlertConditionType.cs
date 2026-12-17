namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>Values of the <c>AlertConditionType</c> column, stored by name (data model section 0).</summary>
public enum AlertConditionType
{
    PriceAbove,
    PriceBelow,
    ChangePercentAbove,
    ChangePercentBelow,
    AllTimeHigh,
    AllTimeLow,
    BackInStock,
}
