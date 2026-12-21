using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.RelativeTime;

/// <summary>
/// The phrases of design document section 5.4 that <c>relative-time.js</c> needs, read from <c>DisplayFormatter.resx</c>.
/// Placeholders stay as <c>{0}</c>; the script replaces them with the count.
/// </summary>
public sealed record RelativeTimePhrases(
    string JustNow,
    string MinutesOne,
    string MinutesMany,
    string HoursOne,
    string HoursMany,
    string DaysOne,
    string DaysMany,
    string Date)
{
    /// <summary>Reads the phrases from the formatter resources; <paramref name="date"/> is the text for seven days or more.</summary>
    public static RelativeTimePhrases Create(IStringLocalizer<DisplayFormatter> localizer, string date)
    {
        ArgumentNullException.ThrowIfNull(localizer);

        return new RelativeTimePhrases(
            localizer["JustNow"].Value,
            localizer["MinutesAgoOne"].Value,
            localizer["MinutesAgoMany"].Value,
            localizer["HoursAgoOne"].Value,
            localizer["HoursAgoMany"].Value,
            localizer["DaysAgoOne"].Value,
            localizer["DaysAgoMany"].Value,
            date);
    }

    /// <summary>The <c>data-</c> attribute names and values the script reads (camel case in the script's <c>dataset</c>).</summary>
    public IReadOnlyList<KeyValuePair<string, string>> DataAttributes() =>
    [
        new("data-just-now", JustNow),
        new("data-minutes-one", MinutesOne),
        new("data-minutes-many", MinutesMany),
        new("data-hours-one", HoursOne),
        new("data-hours-many", HoursMany),
        new("data-days-one", DaysOne),
        new("data-days-many", DaysMany),
        new("data-date", Date),
    ];
}
