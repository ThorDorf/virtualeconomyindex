using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>The sample content pages (data model section 5): two articles, one glossary term, one methodology page, one update page and one marketplace profile.</summary>
internal static class SiteSampleContent
{
    public const string UpdateUrlPath = "/cs2/updates/kilowatt-case-release/";

    public const string RedirectFromPath = "/cs2/items/ak-47-red-line/";

    public const string RedirectToPath = "/cs2/items/ak-47-redline/";

    public const string RedirectReason = "Sample: the item slug was corrected before release.";

    public static IReadOnlyList<SiteSampleContentPage> Pages { get; } =
    [
        new(
            ContentType.Article,
            "/learn/how-cs2-skin-prices-work/",
            "content/learn/how-cs2-skin-prices-work.md",
            "How CS2 skin prices work",
            "How marketplaces, fees and liquidity combine into the price of a Counter-Strike 2 skin.",
            false,
            null,
            null,
            40),
        new(
            ContentType.Article,
            "/learn/what-is-float-value/",
            "content/learn/what-is-float-value.md",
            "What is float value?",
            "The float value of a Counter-Strike 2 skin decides its exterior and often its price.",
            false,
            null,
            null,
            35),
        new(
            ContentType.GlossaryTerm,
            "/glossary/float-value/",
            "content/glossary/float-value.md",
            "Float value",
            "A number from 0 to 1 that sets the wear of a skin.",
            false,
            null,
            null,
            35),
        new(
            ContentType.Methodology,
            "/methodology/cs2-100/",
            "content/methodology/cs2-100.md",
            "How the CS2 100 index is built",
            "Constituents, weights, rebalancing and the divisor of the VEI CS2 100 index.",
            false,
            "Index",
            "cs2-100",
            30),
        new(
            ContentType.Update,
            UpdateUrlPath,
            "content/cs2/updates/kilowatt-case-release.md",
            "Kilowatt Case release",
            "What the Kilowatt Case and its collection did to prices in the first days after release.",
            true,
            null,
            null,
            10),
        new(
            ContentType.MarketplaceProfile,
            "/marketplaces/skinport/",
            "content/marketplaces/skinport.md",
            "Skinport",
            "Fees, payment methods and what to know before buying or selling on Skinport.",
            false,
            "Marketplace",
            "skinport",
            20),
    ];
}
