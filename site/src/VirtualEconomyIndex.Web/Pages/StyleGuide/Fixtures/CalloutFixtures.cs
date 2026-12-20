using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample content for the callout style guide examples. Fixed values only.</summary>
public static class CalloutFixtures
{
    /// <summary>A one-sentence body, as an editor writes an information note.</summary>
    public static HtmlString ShortBody { get; } = new(
        "Prices are the lowest ask across marketplaces with a current listing, so they can differ from the last sale.");

    /// <summary>A warning body with one sentence of consequence.</summary>
    public static HtmlString WarningBody { get; } = new(
        "Trade-up contracts changed in October 2025. Prices of knives may move quickly for a few days after an update.");

    /// <summary>A takeaways body: three rendered list items.</summary>
    public static HtmlString TakeawaysListBody { get; } = new(
        "<ul><li>The lowest ask is the reference price of an item.</li>" +
        "<li>Prices refresh every 5 to 15 minutes.</li>" +
        "<li>Every marketplace fee is shown separately.</li></ul>");

    /// <summary>The longest realistic body: several paragraphs and a list, rendered as editorial content.</summary>
    public static HtmlString LongBody { get; } = new(
        "<p>A price on this site is the median of the lowest asks across marketplaces that have a current listing. " +
        "A marketplace whose latest price is older than the freshness limit is left out, so the figure never mixes " +
        "old and new listings.</p>" +
        "<p>Volume matters as much as price. A thin market can show a low price that no buyer can actually reach in " +
        "quantity, so read the number of listings next to the price before you decide anything.</p>" +
        "<ul><li>Check the number of listings beside the price.</li>" +
        "<li>Compare the same variant, not the same name.</li>" +
        "<li>Look at the thirty-day range before you trust a single day.</li></ul>");
}
