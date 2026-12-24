using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.Items.LastDay;

/// <summary>The <c>LastDay</c> configuration section.</summary>
public sealed class LastDayOptions
{
    public const string SectionName = "LastDay";

    /// <summary>The slugs of the games whose source publishes a price for every hour.</summary>
    public IList<string> Games { get; } = [];

    /// <summary>An item with a new price in fewer of the last 24 hours than this has no graph by the hour: most of its line would be a guess.</summary>
    [Range(2, 24)]
    public int MinimumPricedHours { get; set; } = 12;
}
