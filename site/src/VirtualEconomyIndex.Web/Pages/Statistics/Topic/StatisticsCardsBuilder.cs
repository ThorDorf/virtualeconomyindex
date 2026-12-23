using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>The cards that lead to the statistics pages, each with its figure of today. A page without a figure or a published text gets none.</summary>
public sealed class StatisticsCardsBuilder(
    IStatisticsQuery statisticsQuery,
    IContentDocumentService contentDocuments,
    StatisticFigureText figureText,
    IStringLocalizer<StatisticsTopicModel> text)
{
    public const string PartialPath = "~/Pages/Statistics/Topic/_StatisticsCards.cshtml";

    /// <param name="shownTopic">The topic of the page the cards stand on, which gets no card, or null.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public async Task<IReadOnlyList<StatisticsCard>> BuildAsync(StatisticsTopicDescriptor? shownTopic, CancellationToken cancellationToken)
    {
        var cards = new List<StatisticsCard>();
        foreach (var topic in StatisticsTopicDescriptor.All.Where(topic => topic != shownTopic))
        {
            var path = StatisticsPaths.Topic(topic.Slug);
            var statistics = await statisticsQuery.GetAsync(topic.Slug, cancellationToken);
            var figure = statistics?.Figures.Where(candidate => candidate.HasValue && topic.CardFigures.Any(name => candidate.Key == topic.Key(name))).MaxBy(candidate => candidate.Value);
            if (figure is not null && figureText.Format(figure) is { } value && await contentDocuments.GetByUrlPathAsync(path, cancellationToken) is not null)
            {
                cards.Add(new StatisticsCard(path, value, text["Card." + figure.Key[(topic.Slug.Length + 1)..]].Value, topic.Tint));
            }
        }

        return cards;
    }
}
