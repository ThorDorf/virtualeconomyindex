namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>One row of the fee table: the fee, its amount and the date it was last checked.</summary>
public sealed record MarketplaceProfileFeeRow(string Name, string Amount, string LastChecked);
