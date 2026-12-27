namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>Visits from one source that began on one page.</summary>
/// <param name="Source">Where the visitors came from.</param>
/// <param name="Path">The page.</param>
/// <param name="Count">How many visits.</param>
/// <param name="ChoiceMark">Which address of the page (<see cref="PageChoiceReader"/>), or an empty text for the page itself.</param>
public sealed record VisitorLanding(string Source, string Path, long Count, string ChoiceMark = "");
