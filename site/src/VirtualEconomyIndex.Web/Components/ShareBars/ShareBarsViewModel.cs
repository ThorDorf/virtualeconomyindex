namespace VirtualEconomyIndex.Web.Components.ShareBars;

/// <summary>The data the share bars view prints.</summary>
public sealed record ShareBarsViewModel(string Label, string Tint, IReadOnlyList<ShareBar> Bars);
