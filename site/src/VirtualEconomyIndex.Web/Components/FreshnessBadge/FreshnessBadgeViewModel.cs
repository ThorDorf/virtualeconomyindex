using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.FreshnessBadge;

/// <summary>The values the FreshnessBadge markup is written from; every value is resolved by <see cref="FreshnessBadgeViewComponent"/>.</summary>
/// <param name="ObservedAt">When the price was observed.</param>
/// <param name="Level">How old the observation is.</param>
/// <param name="LevelClass">The lower-case class modifier of <paramref name="Level"/>.</param>
/// <param name="Word">The localised word of the level: "Fresh", "Ageing" or "Stale".</param>
/// <param name="ShowTime">Whether the relative time is printed.</param>
public sealed record FreshnessBadgeViewModel(
    DateTimeOffset ObservedAt,
    FreshnessLevel Level,
    string LevelClass,
    string Word,
    bool ShowTime)
{
    /// <summary>True when the word is printed visibly: the stale level always shows "Stale".</summary>
    public bool WordIsVisible => Level == FreshnessLevel.Stale;

    /// <summary>True when the word is printed for assistive technology only: fresh or ageing without the time.</summary>
    public bool WordIsHidden => Level != FreshnessLevel.Stale && !ShowTime;

    /// <summary>True when the relative time is printed: always for stale, otherwise when <see cref="ShowTime"/> is set.</summary>
    public bool TimeIsShown => ShowTime || Level == FreshnessLevel.Stale;
}
