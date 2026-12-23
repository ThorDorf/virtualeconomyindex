using VirtualEconomyIndex.Data.Queries.Content;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>What the page of one topic shows around its text.</summary>
/// <param name="Slug">The topic.</param>
/// <param name="HeadlineFigure">The figure printed large when the page draws no line of an index.</param>
/// <param name="CardFigures">The figure on the card that leads to the page; of several, the largest one of today.</param>
/// <param name="Tint">The colour of that card and of the stage, hue step 0 to 11.</param>
/// <param name="MethodologyPath">How the figures are calculated.</param>
/// <param name="IndexSlug">The index whose chart other sites may show, or null.</param>
public sealed record StatisticsTopicDescriptor(
    string Slug,
    string HeadlineFigure,
    IReadOnlyList<string> CardFigures,
    int Tint,
    string MethodologyPath,
    string? IndexSlug = null)
{
    /// <summary>Every topic, in the order in which a page links to the others.</summary>
    public static IReadOnlyList<StatisticsTopicDescriptor> All { get; } =
    [
        new(
            StatisticsTopics.CasePrices,
            "median-case-price",
            ["median-case-price"],
            6,
            "/methodology/reference-price/",
            "cs2-case-index"),
        new(
            StatisticsTopics.MostExpensiveSkins,
            "items-above-1000",
            ["items-above-1000"],
            3,
            "/methodology/reference-price/"),
        new(
            StatisticsTopics.MarketplaceFees,
            "lowest-seller-fee",
            ["lowest-seller-fee"],
            9,
            "/methodology/marketplace-fees/"),
        new(
            StatisticsTopics.SkinPriceTrends,
            "losers-share-30-days",
            ["losers-share-30-days", "gainers-share-30-days"],
            7,
            "/methodology/price-change/",
            "cs2-100"),
    ];

    public static StatisticsTopicDescriptor? Find(string topicSlug) => All.FirstOrDefault(topic => string.Equals(topic.Slug, topicSlug, StringComparison.Ordinal));

    public string Key(string figureName) => Slug + "." + figureName;
}
