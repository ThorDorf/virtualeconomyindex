using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.ArticleLayout;
using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample content for the article layout style guide examples and its layout test.</summary>
public static class ArticleLayoutFixtures
{
    private const string Title = "How a reference price is made";

    /// <summary>The longest realistic title.</summary>
    public const string LongTitle = "Steam Market or third-party marketplaces: the real price gap, and what a seller keeps after every fee";

    /// <summary>The body as the content pipeline renders it.</summary>
    public static IHtmlContent Body { get; } = new HtmlString(
        "<p>A reference price is the median of the lowest asks across marketplaces.</p>"
        + "<h2 id=\"which-prices-count\">Which prices count?</h2><p>Each marketplace contributes its lowest current ask.</p>"
        + "<h3 id=\"old-prices\">Old prices</h3><p>A price that is too old is left out.</p>"
        + "<h2 id=\"why-the-median\">Why the median?</h2><p>One unusual listing does not move it.</p>");

    /// <summary>Every section of the layout.</summary>
    public static ArticleLayoutModel Full { get; } = new(
        Title,
        Trail(Title),
        AuthorBoxFixtures.Name,
        "alex-example",
        AuthorBoxFixtures.PortraitUrl,
        AuthorBoxFixtures.Role,
        AuthorBoxFixtures.Biography,
        new DateTimeOffset(2026, 12, 3, 0, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero),
        [
            "The reference price is a median, not an average.",
            "Each marketplace counts once.",
            "Old prices are left out.",
        ],
        [new("Which prices count?", "which-prices-count"), new("Why the median?", "why-the-median")],
        [new("Steam Community Market", "https://steamcommunity.com/market/"), new("Counter-Strike 2 on Steam", "https://store.steampowered.com/app/730/CounterStrike_2/")],
        [new("Float values and wear explained", "/learn/float-values-and-wear-explained/"), new("Steam fee calculator", "/cs2/tools/steam-fee/")]);

    /// <summary>An article without key takeaways.</summary>
    public static ArticleLayoutModel WithoutTakeaways { get; } = Full with { Takeaways = [] };

    /// <summary>An article that was never updated.</summary>
    public static ArticleLayoutModel WithoutUpdateDate { get; } = Full with { UpdatedOn = null };

    /// <summary>An article with the longest realistic title.</summary>
    public static ArticleLayoutModel WithLongTitle { get; } = Full with { Title = LongTitle, Breadcrumb = Trail(LongTitle) };

    private static IReadOnlyList<BreadcrumbItem> Trail(string title) => [new("Home", "/"), new("Learn", "/learn/"), new(title, null)];
}
