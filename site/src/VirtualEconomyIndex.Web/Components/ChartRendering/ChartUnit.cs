namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>What the values of a chart are, which decides how value labels are printed (design document section 5).</summary>
public enum ChartUnit
{
    /// <summary>Prices in United States dollars.</summary>
    Currency,

    /// <summary>Index values with two decimals.</summary>
    IndexPoints,

    /// <summary>Percentages.</summary>
    Percent,

    /// <summary>Changes in percent, printed with their sign.</summary>
    PercentChange,
}
