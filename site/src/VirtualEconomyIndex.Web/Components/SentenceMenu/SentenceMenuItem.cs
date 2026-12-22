namespace VirtualEconomyIndex.Web.Components.SentenceMenu;

/// <summary>One entry of a sentence menu. <paramref name="Detail"/> is a short figure at the end of the row, such as a price.</summary>
public sealed record SentenceMenuItem(string Text, string Url, bool IsCurrent = false, string? ImageKey = null, string? Detail = null);
