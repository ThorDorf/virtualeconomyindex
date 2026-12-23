using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>
/// The lists an item list ends with: the groups inside it, or else the ones that follow it beside it. The last is followed by the first, so
/// every list is linked from as many others. A list without a picture to show is left out.
/// </summary>
public sealed class ItemListNeighbours(
    IGameHubQuery gameHubQuery,
    IItemListQuery itemListQuery,
    IPageIndexStateResolver indexStates,
    TradingCardFactory tradingCards,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    IStringLocalizer<ItemListText> text,
    IOptions<ItemListOptions> options)
{
    private static readonly ItemListFilter NoFilter = new(null, null, null);

    public async Task<IReadOnlyList<ItemListNeighbour>> BuildAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken)
    {
        if (await gameHubQuery.GetAsync(gameSlug, cancellationToken) is not { } hub)
        {
            return [];
        }

        var neighbours = new List<ItemListNeighbour>();
        foreach (var category in Candidates(hub.Categories, categoryPath).Take(options.Value.NeighbourCandidateCount))
        {
            if (neighbours.Count == options.Value.NeighbourCount)
            {
                break;
            }

            if (await BuildAsync(gameSlug, category, cancellationToken) is { } neighbour)
            {
                neighbours.Add(neighbour);
            }
        }

        return neighbours;
    }

    /// <summary>The filled categories inside the given one; without any, those beside it, starting behind it.</summary>
    internal static IEnumerable<GameHubCategoryReadModel> Candidates(IReadOnlyList<GameHubCategoryReadModel> categories, string categoryPath)
    {
        ArgumentNullException.ThrowIfNull(categories);
        ArgumentNullException.ThrowIfNull(categoryPath);

        var inside = ChildrenOf(categories, categoryPath);
        if (inside.Any(category => category.ItemCount > 0))
        {
            return inside.Where(category => category.ItemCount > 0);
        }

        var beside = ChildrenOf(categories, ParentOf(categoryPath));
        var position = beside.FindIndex(category => category.Path == categoryPath);
        return beside.Skip(position + 1).Concat(beside.Take(Math.Max(position, 0))).Where(category => category.ItemCount > 0);
    }

    private static List<GameHubCategoryReadModel> ChildrenOf(IReadOnlyList<GameHubCategoryReadModel> categories, string parentPath) =>
        [.. categories.Where(category => ParentOf(category.Path) == parentPath)];

    private static string ParentOf(string path) => path.LastIndexOf('/') is var slash and >= 0 ? path[..slash] : string.Empty;

    private async Task<ItemListNeighbour?> BuildAsync(string gameSlug, GameHubCategoryReadModel category, CancellationToken cancellationToken)
    {
        // A Hidden list answers 404, so nothing may link to it.
        var path = GameHubPaths.Category(gameSlug, category.Path);
        if (await indexStates.ResolveAsync(path, cancellationToken) == IndexState.Hidden)
        {
            return null;
        }

        var page = new PagedRequest(1, options.Value.NeighbourItemCount);
        var list = await itemListQuery.GetAsync(gameSlug, category.Path, NoFilter, ItemListSort.PriceDescending, page, cancellationToken);
        var priced = list?.Items.Where(item => item.ReferencePrice is not null).ToList() ?? [];
        var cards = priced
            .Select(item => tradingCards.Create(gameSlug, item.AttributesJson, [], itemName: item.Name, imageSourceUrl: item.ImageSourceUrl))
            .OfType<TradingCardContent>()
            .ToList();
        var imageKey = priced.FirstOrDefault(item => !string.IsNullOrWhiteSpace(item.ImageSourceUrl))?.ImageSourceUrl;
        if (cards.Count == 0 && imageKey is null)
        {
            return null;
        }

        return new ItemListNeighbour(
            category.Name,
            path,
            text["NeighbourTopPrice", formatter.FormatPrice(priced[0].ReferencePrice!.Amount)].Value,
            cards.Count > 0 ? cards[0].Look.Hue : pictureColour.GetHueStep(imageKey, gameSlug),
            imageKey,
            cards);
    }
}
