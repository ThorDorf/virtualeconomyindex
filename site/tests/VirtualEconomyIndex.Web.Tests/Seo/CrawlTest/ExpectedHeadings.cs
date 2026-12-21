namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>The H2 texts of each page type, in order (the table of playbook section 3.3, as data).</summary>
public static class ExpectedHeadings
{
    private static readonly string[] CollectionAndList = ["Items", "Group summary", "Related groups"];

    public static readonly IReadOnlyDictionary<CrawlPageType, IReadOnlyList<string>> ByPageType =
        new Dictionary<CrawlPageType, IReadOnlyList<string>>
        {
            [CrawlPageType.Item] =
            [
                "Price by marketplace", "Price history", "Variants", "Data summary", "Liquidity and volume", "Contained in",
                "Related items", "Tools for this item",
            ],
            [CrawlPageType.Variant] = ["Price by marketplace", "Price history", "Other variants", "Data summary"],
            [CrawlPageType.Case] =
            [
                "Contents by rarity", "Expected value", "Price history", "Price by marketplace", "Data summary", "Related cases",
            ],
            [CrawlPageType.Collection] = CollectionAndList,
            [CrawlPageType.ItemList] = CollectionAndList,
            [CrawlPageType.Marketplace] = ["Fees", "Price level", "Coverage", "Compare with"],
            [CrawlPageType.Comparison] = ["Fees", "Prices", "Liquidity", "Method"],
            [CrawlPageType.Index] = ["Chart", "Constituents", "Methodology summary", "Cite this index"],

            // "Gainers or losers table": a movers page has the one its address names.
            [CrawlPageType.Movers] = ["Gainers", "Losers", "How movers are filtered"],
            [CrawlPageType.Tool] = ["How it works", "Worked example", "Related tools"],

            // "The case or collection": a release page has the one it is about.
            [CrawlPageType.Release] = ["New items", "The case", "The collection", "What changed", "Related"],
        };
}
