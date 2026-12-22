namespace VirtualEconomyIndex.Worker.Jobs.ReferencePriceJob;

/// <summary>The range of the percent columns of <c>reference_prices</c>, <c>DECIMAL(9,4)</c>. One value outside it would make MySQL refuse the whole batch.</summary>
internal static class PercentColumn
{
    private const decimal Maximum = 99_999.9999m;

    /// <summary>The percentage, or <c>null</c> when it does not fit: such a number says nothing about a price.</summary>
    public static decimal? InRange(decimal? percent) => percent is { } value && Math.Abs(value) <= Maximum ? value : null;
}
