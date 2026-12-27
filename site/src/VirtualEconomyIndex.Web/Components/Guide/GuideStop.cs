namespace VirtualEconomyIndex.Web.Components.Guide;

/// <summary>One stop of the guide.</summary>
/// <param name="Path">The page it stands on.</param>
/// <param name="Target">The part of the page it points at: a selector, and after a bar another one for when the first is not visible.</param>
/// <param name="Title">What to do there.</param>
/// <param name="Text">Why, in one short sentence.</param>
public sealed record GuideStop(string Path, string Target, string Title, string Text);
