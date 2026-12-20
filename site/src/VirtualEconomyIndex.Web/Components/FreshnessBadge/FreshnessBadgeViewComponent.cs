using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.FreshnessBadge;

/// <summary>
/// A dot and text that say how old a price is (design document section 4.1). The level comes from
/// <see cref="IDisplayFormatter.GetFreshnessLevel"/> with the clock of <see cref="IDisplayClock"/>, so the style guide
/// can fix the time. Fresh and ageing show the relative time; stale shows the word "Stale" and then the relative time.
/// </summary>
public sealed class FreshnessBadgeViewComponent : ViewComponent
{
    private readonly IDisplayFormatter displayFormatter;
    private readonly IDisplayClock displayClock;
    private readonly IStringLocalizer<FreshnessBadgeViewComponent> localizer;

    public FreshnessBadgeViewComponent(
        IDisplayFormatter displayFormatter,
        IDisplayClock displayClock,
        IStringLocalizer<FreshnessBadgeViewComponent> localizer)
    {
        this.displayFormatter = displayFormatter ?? throw new ArgumentNullException(nameof(displayFormatter));
        this.displayClock = displayClock ?? throw new ArgumentNullException(nameof(displayClock));
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
    }

    /// <summary>Builds the badge.</summary>
    /// <param name="observedAt">The instant the price was observed. Required.</param>
    /// <param name="showTime">When false, the relative time is omitted; fresh and ageing then print a visually hidden word.</param>
    public IViewComponentResult Invoke(DateTimeOffset observedAt, bool showTime = true)
    {
        var level = displayFormatter.GetFreshnessLevel(observedAt, displayClock.UtcNow);

        var label = level switch
        {
            FreshnessLevel.Fresh => localizer["Fresh"].Value,
            FreshnessLevel.Ageing => localizer["Ageing"].Value,
            _ => localizer["Stale"].Value,
        };

        var model = new FreshnessBadgeViewModel(
            ObservedAt: observedAt,
            ShowTime: showTime,
            IsStale: level == FreshnessLevel.Stale,
            LevelClass: level.ToString().ToLowerInvariant(),
            Label: label);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/FreshnessBadge/Default.cshtml", model);
    }
}
