using VirtualEconomyIndex.Data.Queries.Marketplaces;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.Profile;

/// <summary>What the section classes of the marketplace profile receive (task WEB-036, convention W11).</summary>
public sealed record MarketplaceProfileContext(MarketplacePageReadModel Marketplace);
