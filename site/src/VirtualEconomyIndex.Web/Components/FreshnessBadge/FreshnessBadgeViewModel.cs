namespace VirtualEconomyIndex.Web.Components.FreshnessBadge;

/// <summary>The values the FreshnessBadge markup is written from; every value is resolved by <see cref="FreshnessBadgeViewComponent"/>.</summary>
/// <param name="ObservedAt">The instant the price was observed; the relative time is printed from it.</param>
/// <param name="ShowTime">Whether the relative time is printed.</param>
/// <param name="IsStale">Whether the level is stale; the word "Stale" is then always printed.</param>
/// <param name="LevelClass">The lower-case level, <c>fresh</c>, <c>ageing</c> or <c>stale</c>, for the class modifier.</param>
/// <param name="Label">The localised word of the level: "Fresh", "Ageing" or "Stale".</param>
public sealed record FreshnessBadgeViewModel(
    DateTimeOffset ObservedAt,
    bool ShowTime,
    bool IsStale,
    string LevelClass,
    string Label);
