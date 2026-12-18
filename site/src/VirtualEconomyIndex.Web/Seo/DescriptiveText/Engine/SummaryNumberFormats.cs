using System.Globalization;

namespace VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

/// <summary>Formats the numbers of data-summary sentences in the culture <c>en-US</c>.</summary>
public static class SummaryNumberFormats
{
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>United States dollars with two decimals: <c>$1,234.56</c>.</summary>
    public static string Money(decimal value) => value.ToString("C2", Culture);

    /// <summary>The absolute value with one decimal and no sign: <c>12.5</c>.</summary>
    public static string Percent(decimal value) => Math.Abs(value).ToString("N1", Culture);

    /// <summary>A whole number with thousands separators: <c>1,234</c>.</summary>
    public static string Count(int value) => value.ToString("N0", Culture);

    /// <summary>An English ordinal: <c>1st</c>, <c>2nd</c>, <c>3rd</c>, <c>4th</c>, <c>11th</c>, <c>22nd</c>.</summary>
    public static string Ordinal(int value)
    {
        var lastTwoDigits = Math.Abs(value % 100);
        var suffix = lastTwoDigits is >= 11 and <= 13
            ? "th"
            : Math.Abs(value % 10) switch
            {
                1 => "st",
                2 => "nd",
                3 => "rd",
                _ => "th",
            };
        return value.ToString("N0", Culture) + suffix;
    }

    /// <summary>A multiple with one decimal: <c>2.5</c>.</summary>
    public static string Multiple(decimal value) => value.ToString("N1", Culture);
}
