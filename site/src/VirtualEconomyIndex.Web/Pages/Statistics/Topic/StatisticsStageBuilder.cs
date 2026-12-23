using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>
/// The opening of a statistics page: the line of the index the text draws, or else the headline figure. The page of the most
/// expensive skins shows the item that leads the ranking today.
/// </summary>
public sealed class StatisticsStageBuilder(
    IEditorialShowcaseBuilder showcaseBuilder,
    IStatisticsQuery statisticsQuery,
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

        var showcase = await showcaseBuilder.BuildAsync(document, cancellationToken);
        var stage = showcase.ToStage(document.FrontMatter.Title, text["Lead." + topic.Slug].Value, trail) with
        {
            ActionText = text["CiteAction"].Value,
            ActionUrl = CitationAnchor,
        };
        if (showcase.Points.Count > 1)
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

        // The builder finds the picture and its colour; the number stays that of the dearest version, not of the version its page opens with.
        var item = items[0];
        var showcase = await showcaseBuilder.BuildAsync(
            document with { FrontMatter = document.FrontMatter with { RelatedItems = [item.ItemSlug] } }, cancellationToken);
        return stage with
        {
            ImageKey = showcase.ImageKey,
            Tint = showcase.Tint,
            Note = VariantLabels.Shown(item.VariantLabel) is { } label ? text["LeadingItemVersion", item.ItemName, label].Value : text["LeadingItem", item.ItemName].Value,
        };
    }
}
