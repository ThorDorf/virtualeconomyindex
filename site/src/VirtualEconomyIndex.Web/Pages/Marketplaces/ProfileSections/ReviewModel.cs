using VirtualEconomyIndex.Web.Pages.EditorialSupport;

namespace VirtualEconomyIndex.Web.Pages.Marketplaces.ProfileSections;

/// <summary>The model of <c>_Review.cshtml</c>.</summary>
/// <param name="MarketplaceName">The name of the marketplace.</param>
/// <param name="Body">The rendered text.</param>
/// <param name="UpdatedOn">The day the text last changed.</param>
public sealed record ReviewModel(string MarketplaceName, ContentBodyViewModel Body, DateOnly UpdatedOn);
