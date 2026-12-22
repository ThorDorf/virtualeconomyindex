using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>The data of the price level chart; values are percentages.</summary>
public sealed record MarketplaceProfilePriceLevel(
    IReadOnlyList<ChartPoint> Points,
    string Title,
    string Summary,
    ChartRange Range);
