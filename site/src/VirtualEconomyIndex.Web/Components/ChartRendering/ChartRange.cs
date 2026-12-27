namespace VirtualEconomyIndex.Web.Components.ChartRendering;

/// <summary>The time ranges of a chart (design document section 4.2); the default is <see cref="NinetyDays"/>.</summary>
public enum ChartRange
{
    /// <summary>The last 24 hours, one price for every hour. Only the pages of items and cases offer it.</summary>
    OneDay,

    /// <summary>The last 7 days.</summary>
    SevenDays,

    /// <summary>The last 30 days.</summary>
    ThirtyDays,

    /// <summary>The last 90 days, the default range.</summary>
    NinetyDays,

    /// <summary>The last year.</summary>
    OneYear,

    /// <summary>The whole history.</summary>
    All,
}
