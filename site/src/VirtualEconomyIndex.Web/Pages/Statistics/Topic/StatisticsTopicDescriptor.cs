using VirtualEconomyIndex.Data.Queries.Content;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>What the page of one topic shows around its text.</summary>
/// <param name="Slug">The topic.</param>
/// <param name="HeadlineFigure">The figure printed large when the page draws no line of an index.</param>
/// <param name="TileFigures">The figures in the row above the text.</param>
/// <param name="MethodologyPath">How the figures are calculated.</param>
/// <param name="IndexSlug">The index whose chart other sites may show, or null.</param>
public sealed record StatisticsTopicDescriptor(
    string Slug,
    string HeadlineFigure,
    IReadOnlyList<string> TileFigures,
    string MethodologyPath,
    string? IndexSlug = null)
{
    /// <summary>Every topic, in the order in which a page links to the others.</summary>
    public static IReadOnlyList<StatisticsTopicDescriptor> All { get; } =
    [
        new(
            StatisticsTopics.CasePrices,
            "median-case-price",
            ["median-case-price", "cheapest-case-price", "most-expensive-case-price", "cases-down-30-days"],
            "/methodology/reference-price/",
            "cs2-case-index"),
        new(
            StatisticsTopics.MostExpensiveSkins,
            "top-price",
            ["items-above-10000", "items-above-1000", "items-above-100"],
            "/methodology/reference-price/"),
        new(
            StatisticsTopics.MarketplaceFees,
            "median-seller-fee",
            ["lowest-seller-fee", "highest-seller-fee", "marketplaces-tracked", "fees-confirmed"],
            "/methodology/marketplace-fees/"),
        new(
            StatisticsTopics.SkinPriceTrends,
            "losers-share-30-days",
            ["gainers-share-30-days", "losers-share-30-days", "cs2-100-value", "cs2-100-change-30-days"],
            "/methodology/price-change/",
            "cs2-100"),
    ];

    public static StatisticsTopicDescriptor? Find(string topicSlug) => All.FirstOrDefault(topic => string.Equals(topic.Slug, topicSlug, StringComparison.Ordinal));

    public string Key(string figureName) => Slug + "." + figureName;
}
