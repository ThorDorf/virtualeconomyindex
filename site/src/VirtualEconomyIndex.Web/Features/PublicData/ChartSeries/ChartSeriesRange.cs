namespace VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

/// <summary>The free ranges of the <c>range</c> query parameter; every other value, locked ranges included, is not served here.</summary>
public static class ChartSeriesRange
{
    public const string QueryParameterName = "range";

    private static readonly Dictionary<string, int> DaysByValue = new(StringComparer.Ordinal)
    {
        ["7-days"] = 7,
        ["30-days"] = 30,
        ["90-days"] = 90,
    };

    /// <summary>The default when the parameter is absent.</summary>
    public const string Default = "90-days";

    /// <summary>The number of days of <paramref name="value"/> (<c>null</c> means the default), or <c>false</c> for any other value.</summary>
    public static bool TryGetDays(string? value, out int days) => DaysByValue.TryGetValue(value ?? Default, out days);
}
