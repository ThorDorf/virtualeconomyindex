using VirtualEconomyIndex.Web.Components.ShareBars;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.ProfileSections;

/// <summary>An example sale: what the seller keeps and what the marketplace takes, as shares of the price.</summary>
/// <param name="Heading">The sale in one line.</param>
/// <param name="Bars">The two parts of the price.</param>
/// <param name="Note">What the numbers leave out; null when nothing.</param>
/// <param name="Hue">The hue of the marketplace.</param>
public sealed record SaleExample(string Heading, IReadOnlyList<ShareBar> Bars, string? Note, int? Hue);
