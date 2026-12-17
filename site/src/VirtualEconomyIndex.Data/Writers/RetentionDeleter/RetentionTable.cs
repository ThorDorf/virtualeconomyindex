#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Data.Writers;
#pragma warning restore IDE0130

/// <summary>
/// A price table whose old rows are deleted by <see cref="IRetentionDeleter"/>. There is no value for
/// <c>price_rollups_daily</c> or <c>reference_price_daily</c>, which are never deleted (data model section 3).
/// </summary>
public enum RetentionTable
{
    PriceObservations,
    PriceRollupsHourly,
    ReferencePriceHourly,
}
