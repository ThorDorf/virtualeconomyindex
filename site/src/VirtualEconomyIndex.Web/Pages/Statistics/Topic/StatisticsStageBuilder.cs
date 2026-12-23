using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>
/// The opening of a statistics page: the line of its index, or else the headline figure. The page of the most
/// expensive skins shows the item that leads the ranking today.
/// </summary>
public sealed class StatisticsStageBuilder(
    IEditorialShowcaseBuilder showcaseBuilder,
    IStatisticsQuery statisticsQuery,
    IIndexListQuery indexListQuery,
    IndexCloseStageBuilder indexStageBuilder,
    StatisticFigureText figureText,
    IStringLocalizer<StatisticsTopicModel> text)
{
    public const string CitationAnchor = "#cite";

    public async Task<StageContent> BuildAsync(
        StatisticsTopicDescriptor topic,
        StatisticsReadModel statistics,
        ContentDocument document,
        IReadOnlyList<BreadcrumbItem> trail,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(topic);
        ArgumentNullException.ThrowIfNull(statistics);
        ArgumentNullException.ThrowIfNull(document);

        var index = topic.IndexSlug is null ? null : (await indexListQuery.GetAsync(cancellationToken)).Indexes.FirstOrDefault(candidate => candidate.Slug == topic.IndexSlug);
        var indexStage = indexStageBuilder.Build(index, document.FrontMatter.Title, trail);
        var stage = (indexStage ?? new StageContent(document.FrontMatter.Title, Trail: trail)) with
        {
            Lead = text["Lead." + topic.Slug].Value,
            Tint = topic.Tint,
            ActionText = text["CiteAction"].Value,
            ActionUrl = CitationAnchor,
        };
        if (indexStage is not null)
        {
            return stage;
        }

        var headline = statistics.Figures.First(figure => figure.Key == topic.Key(topic.HeadlineFigure));
        stage = stage with
        {
            Number = figureText.Format(headline),
            Note = headline.HasValue ? text["Note." + topic.HeadlineFigure].Value : null,
            UpdatedAt = headline.ObservedAtUtc is { } observedAtUtc ? new DateTimeOffset(observedAtUtc, TimeSpan.Zero) : null,
        };

        return topic.Slug == StatisticsTopics.MostExpensiveSkins
            ? await WithLeadingItemAsync(stage, document, cancellationToken)
            : stage;
    }

    private async Task<StageContent> WithLeadingItemAsync(StageContent stage, ContentDocument document, CancellationToken cancellationToken)
    {
        var items = await statisticsQuery.GetMostExpensiveSkinsAsync(1, cancellationToken);
        if (items.Count == 0)
        {
            return stage;
        }

        var showcase = await showcaseBuilder.BuildAsync(
            document with { FrontMatter = document.FrontMatter with { RelatedItems = [items[0].ItemSlug] } }, cancellationToken);
        return stage with { ImageKey = showcase.ImageKey, Tint = showcase.Tint ?? stage.Tint };
    }
}
