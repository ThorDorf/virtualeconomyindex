namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>One statistic tile. An empty value prints the missing-value mark; <paramref name="Note"/> then says why.</summary>
public sealed record MarketplaceProfileTile(string Label, string Value, string? FullValue = null, string? Note = null);
