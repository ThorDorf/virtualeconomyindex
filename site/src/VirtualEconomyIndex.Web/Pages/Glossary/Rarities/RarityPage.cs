using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Rarities;

/// <summary>The page of the colours of a skin: all of them in order with their odds and usual price, then the cheapest and the most expensive skin of each.</summary>
/// <param name="Trail">The breadcrumb.</param>
/// <param name="Steps">The colours, the most common first.</param>
/// <param name="Surprise">Two skins that show that a rarer colour can cost less, or null while no such pair exists.</param>
public sealed record RarityPage(IReadOnlyList<BreadcrumbItem> Trail, IReadOnlyList<RarityStep> Steps, RaritySurprise? Surprise);

/// <summary>One colour.</summary>
/// <param name="Key">Its name in the texts and the styles.</param>
/// <param name="Path">The page it leads to.</param>
/// <param name="CaseOddsPercent">The chance from a weapon case, or null when cases do not hold it.</param>
/// <param name="Example">The skin that stands for it.</param>
/// <param name="UsualPrice">The middle price of its skins.</param>
/// <param name="Cheapest">Its cheapest skin, or null with too few skins to compare.</param>
/// <param name="MostExpensive">Its most expensive skin, or null with too few skins to compare.</param>
public sealed record RarityStep(
    string Key,
    string Path,
    decimal? CaseOddsPercent,
    RarityPriceReadModel Example,
    decimal UsualPrice,
    RarityPriceReadModel? Cheapest,
    RarityPriceReadModel? MostExpensive);

/// <summary>The cheapest skin of a rare colour that costs less than the most expensive one of a common colour.</summary>
public sealed record RaritySurprise(string RareKey, RarityPriceReadModel Rare, string CommonKey, RarityPriceReadModel Common);

/// <summary>What <c>_RarityPage.cshtml</c> shows: the numbers, and the words and articles of the term.</summary>
public sealed record RarityPageViewModel(RarityPage Page, ContentBody Text, IReadOnlyList<EditorialTile> Articles);
