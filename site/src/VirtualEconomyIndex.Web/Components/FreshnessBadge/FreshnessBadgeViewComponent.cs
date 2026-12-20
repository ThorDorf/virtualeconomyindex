using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.FreshnessBadge;

/// <summary>
/// A dot and text that say how old a price is (design document section 4.1). The level comes from the
/// <c>Freshness</c> configuration thresholds; the word carries the meaning and the dot is hidden from assistive technology.
/// </summary>
public sealed class FreshnessBadgeViewComponent : ViewComponent
{
    private readonly IStringLocalizer<FreshnessBadgeViewComponent> localizer;
    private readonly IDisplayFormatter formatter;
    private readonly IDisplayClock clock;

    public FreshnessBadgeViewComponent(
        IStringLocalizer<FreshnessBadgeViewComponent> localizer,
        IDisplayFormatter formatter,
        IDisplayClock clock)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
        this.clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    /// <summary>Builds the badge.</summary>
    /// <param name="observedAt">When the price was observed. Required.</param>
    /// <param name="showTime">Whether the relative time is printed; without it fresh and ageing print a hidden word.</param>
    public IViewComponentResult Invoke(DateTimeOffset observedAt, bool showTime = true)
    {
        var level = formatter.GetFreshnessLevel(observedAt, clock.UtcNow);
        var model = new FreshnessBadgeViewModel(
            ObservedAt: observedAt,
            Level: level,
            LevelClass: level.ToString().ToLowerInvariant(),
            Word: localizer[level.ToString()].Value,
            ShowTime: showTime);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/FreshnessBadge/Default.cshtml", model);
    }
}
