using System.Globalization;

namespace VirtualEconomyIndex.Api.Composition;

/// <summary>The <c>from</c> and <c>to</c> parameters: days as <c>yyyy-MM-dd</c>, both included.</summary>
public readonly record struct ApiDateRange(DateOnly From, DateOnly To)
{
    public const string DateFormat = "yyyy-MM-dd";

    /// <summary>
    /// Reads the range. A missing <paramref name="from"/> is <paramref name="earliest"/> and a missing <paramref name="to"/> is
    /// <paramref name="latest"/>, and a day outside them is moved to them. Days wholly outside give a range that ends before it starts, which
    /// holds nothing. False for a day that cannot be read and for two days in the wrong order.
    /// </summary>
    public static bool TryParse(string? from, string? to, DateOnly earliest, DateOnly latest, out ApiDateRange range)
    {
        range = default;
        if (!TryParseDay(from, earliest, out var first) || !TryParseDay(to, latest, out var last) || (from is not null && to is not null && first > last))
        {
            return false;
        }

        range = new ApiDateRange(first < earliest ? earliest : first, last > latest ? latest : last);
        return true;
    }

    private static bool TryParseDay(string? text, DateOnly whenMissing, out DateOnly day)
    {
        day = whenMissing;
        return text is null || DateOnly.TryParseExact(text, DateFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out day);
    }
}
