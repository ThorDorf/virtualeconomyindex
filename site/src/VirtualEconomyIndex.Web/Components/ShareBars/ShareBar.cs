namespace VirtualEconomyIndex.Web.Components.ShareBars;

/// <summary>One bar.</summary>
/// <param name="Name">What the share belongs to.</param>
/// <param name="Percent">0 to 100: the part of the window the bar covers.</param>
/// <param name="ValueText">The share as printed.</param>
/// <param name="Url">Where the bar leads, or null for one that is not a link.</param>
/// <param name="LinkText">What the link does, when the name alone does not say it.</param>
public sealed record ShareBar(string Name, decimal Percent, string ValueText, string? Url = null, string? LinkText = null);
