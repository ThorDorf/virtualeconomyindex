using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.SparklineRendering;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Cards;

/// <summary>The price lists on the page of the game, each with its most interesting figure: what the highest level costs, or the biggest move.</summary>
public sealed class PriceListCardsSection(
    ItemPriceListReader reader,
    ItemPriceListViewBuilder viewBuilder,
    ItemPriceListMethodComparer methodComparer,
    ItemPriceListRecipeComparisonBuilder recipeComparisonBuilder,
    IDisplayFormatter formatter,
    IStringLocalizer<ItemPriceListModel> text,
    IOptions<ItemPriceListOptions> options) : IPageSection<GameHubContext>
{
    /// <summary>The group of the lists that are about a goal, such as the highest level of a skill.</summary>
    public const string TrainingKey = "training";

    private const int LineWidth = 300;
    private const int LineHeight = 100;
    private const int LinePadding = 2;

    /// <summary>One card alone is no row; its list stands under the price lists as well.</summary>
    private const int MinimumCardCount = 2;

    /// <summary>The ground reaches below the line.</summary>
    private const int GroundHeight = 130;

    public static string ViewBox { get; } = string.Create(CultureInfo.InvariantCulture, $"{LinePadding} 0 {LineWidth - (2 * LinePadding)} {GroundHeight}");

    public int Order => 420;

    public string PartialPath => "~/Pages/ItemPriceLists/Cards/_PriceListCards.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = context.Hub.Game.Slug;
        if (!options.Value.Games.TryGetValue(gameSlug, out var game))
        {
            return null;
        }

        var training = new List<PriceListCard>();
        var items = new List<PriceListCard>();
        foreach (var (listSlug, definition) in game.Lists.OrderBy(list => list.Value.SortOrder))
        {
            // The most traded items are the exchange board above.
            if (await reader.ReadAsync(gameSlug, listSlug, cancellationToken) is { } list && !(definition.IsRankedByValue && list.Rows.Count > 0))
            {
                var card = await BuildCardAsync(gameSlug, listSlug, definition, list, cancellationToken);
                if (card.Figure is not null || card.LinePoints.Length > 0)
                {
                    (definition.IsTraining ? training : items).Add(card);
                }
            }
        }

        PriceListCardGroup[] groups =
        [
            new(TrainingKey, text["CardsHeadingTraining"].Value, training),
            new("items", text["CardsHeadingItems"].Value, items),
        ];
        return groups.Where(group => group.Cards.Count >= MinimumCardCount).ToList();
    }

    private async Task<PriceListCard> BuildCardAsync(
        string gameSlug, string listSlug, ItemPriceListDefinition definition, ItemPriceListReadModel list, CancellationToken cancellationToken)
    {
        var stage = viewBuilder.BuildNextStage(gameSlug, listSlug, list);
        var name = text.ForGame(listSlug + ".LinkText", gameSlug);
        string? figure = null;
        string? note = null;
        var line = (stage.Points ?? []).Select(point => point.Value).ToList();
        if (definition.IsTraining)
        {
            name = text[listSlug + ".Goal"].Value;
            var comparison = await methodComparer.CompareAsync(gameSlug, listSlug, list, cancellationToken);
            if (comparison?.Lead is { } lead)
            {
                stage = recipeComparisonBuilder.WithLead(stage, lead);
                figure = lead.Cost < 0m
                    ? text["CostEarned", formatter.FormatCompactPrice(-lead.Cost)].Value
                    : formatter.FormatCompactPrice(lead.Cost);
                note = stage.Note;
                line = [.. (stage.Points ?? []).Select(point => point.Value)];
            }
            else if (viewBuilder.FindCheapestHighestLevel(gameSlug, listSlug, list) is { } cost)
            {
                figure = formatter.FormatCompactPrice(cost.Cost);
                note = cost.ItemName;
            }
        }
        else if (stage.ChangePercent is { } change && viewBuilder.FindLeadName(gameSlug, listSlug, list) is { } itemName)
        {
            figure = formatter.FormatChangePercent(change);
            note = text["CardNoteMove", itemName, stage.ChangeWindow!].Value;
        }

        var graph = SparklineRenderer.Render(line, LineWidth, LineHeight);
        return new PriceListCard(
            name,
            ItemPriceListReader.PathOf(gameSlug, listSlug),
            figure,
            note,
            stage.Tint ?? options.Value.Games[gameSlug].Tint,
            graph.PolylinePoints,
            graph.IsEmpty ? string.Empty : string.Create(CultureInfo.InvariantCulture, $"{graph.PolylinePoints} {LineWidth - LinePadding},{GroundHeight} {LinePadding},{GroundHeight}"),
            stage.ImageKey);
    }
}
