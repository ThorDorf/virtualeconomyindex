using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

namespace VirtualEconomyIndex.Web.Features.Content.StoryShortCodes;

/// <summary>
/// Reads what an article compares about training a skill. A reference is <c>list/method/item</c>, or <c>list/method/item/level</c>
/// for less than the highest level; a list by itself means its cheapest way.
/// </summary>
public sealed class TrainingStory(ItemPriceListMethodComparer comparer, StoryPanelFactory panels, IStringLocalizer<ItemPriceListModel> listText)
{
    private const char PartSeparator = '/';

    /// <summary>One way to train, or null when it is not configured or a price is missing.</summary>
    public async Task<ItemPriceListMethodCost?> FindAsync(string gameSlug, string reference, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reference);
        return reference.Split(PartSeparator) switch
        {
            [var list, var method, var item] => await comparer.FindCostAsync(gameSlug, list, method, item, level: null, cancellationToken),
            [var list, var method, var item, var level] when int.TryParse(level, NumberStyles.None, CultureInfo.InvariantCulture, out var wanted) =>
                await comparer.FindCostAsync(gameSlug, list, method, item, wanted, cancellationToken),
            _ => null,
        };
    }

    public async Task<StoryPanel?> CreatePanelAsync(string gameSlug, string reference, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reference);
        if (reference.Contains(PartSeparator, StringComparison.Ordinal))
        {
            return await FindAsync(gameSlug, reference, cancellationToken) is { } way
                ? Panel(way.Item, way.Item.Name, panels.Text("TrainingKind", way.MethodName, way.Level), way.Cost, way.Item.UrlPath)
                : null;
        }

        if (await comparer.CompareAsync(gameSlug, reference, cancellationToken) is not { Lead: { } lead })
        {
            return null;
        }

        return Panel(
            lead.Item,
            panels.Text(lead.Cost < 0m ? "TrainingEarns" : "TrainingCosts", listText[reference + ".Choice"].Value),
            lead.Title,
            Math.Abs(lead.Cost),
            ItemPriceListReader.PathOf(gameSlug, reference));

        StoryPanel Panel(ItemPriceListRowReadModel item, string label, string kind, decimal cost, string? url) =>
            new(item.ImageSourceUrl, panels.Tint(item.ImageSourceUrl, gameSlug), label, kind, panels.Money(cost), url);
    }
}
