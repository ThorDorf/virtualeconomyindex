using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Movers.List;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>Reads the items on the start page of a game: the ones every player knows, and those whose price moved most.</summary>
public sealed class GameHubItemReader(
    IItemListQuery itemListQuery,
    IMoversQuery moversQuery,
    IDisplayFormatter formatter,
    IOptions<GameHubOptions> options)
{
    /// <summary>
    /// The items named in the configuration, then the most valuable ones until there are enough. Only items with a real picture
    /// and a price, without the one at <paramref name="pathOnStage"/>.
    /// </summary>
    public async Task<IReadOnlyList<GameHubItem>> ReadKnownAsync(string gameSlug, string? pathOnStage, CancellationToken cancellationToken)
    {
        var chosen = await ReadChosenAsync(gameSlug, cancellationToken);
        if (chosen.Count <= options.Value.KnownItemCount)
        {
            var valuable = await itemListQuery.GetAsync(
                gameSlug,
                null,
                new ItemListFilter(null, null, null) { WithoutSealedProducts = true, IsFixed = true },
                ItemListSort.MarketCapitalisationDescending,
                new PagedRequest(1, options.Value.KnownItemCandidateCount),
                cancellationToken);
            chosen = [.. chosen, .. (valuable?.Items ?? []).Where(HasPictureAndPrice).ExceptBy(chosen.Select(item => item.Slug), item => item.Slug)];
        }

        return
        [
            .. chosen
                .Select(item => new GameHubItem(
                    ShortName(item.Name),
                    DetailOf(item.VariantLabel),
                    ItemPageBodyBuilder.ItemPath(gameSlug, item.Slug),
                    item.ImageSourceUrl,
                    formatter.FormatPrice(item.ReferencePrice!.Amount),
                    Believable(item.ChangePercent7Days)) { CardPriceText = formatter.FormatCardPrice(item.ReferencePrice.Amount) })
                .Where(item => item.Path != pathOnStage)
                .Take(options.Value.KnownItemCount),
        ];
    }

    /// <summary>The largest moves of the week, or those of the day while the game has no week of prices yet; null with too few.</summary>
    public async Task<GameHubMoves?> ReadMovesAsync(string gameSlug, CancellationToken cancellationToken)
    {
        foreach (var windowKey in new[] { MoversWindowKeys.Days7, MoversWindowKeys.Hours24 })
        {
            var up = await ReadMovesAsync(gameSlug, windowKey, MoversDirection.Gainers, cancellationToken);
            var down = await ReadMovesAsync(gameSlug, windowKey, MoversDirection.Losers, cancellationToken);
            if (Math.Min(up.Count, down.Count) >= options.Value.MoveMinimumItemCount)
            {
                return new GameHubMoves(windowKey == MoversWindowKeys.Days7, up, down);
            }
        }

        return null;
    }

    private async Task<IReadOnlyList<GameHubItem>> ReadMovesAsync(string gameSlug, string windowKey, MoversDirection direction, CancellationToken cancellationToken)
    {
        var movers = await moversQuery.GetAsync(gameSlug, windowKey, direction, cancellationToken);
        return
        [
            .. (movers?.Rows ?? [])
                .Where(row => Believable(row.ChangePercent) is not null && ItemDrawing.RealPicture(row.ImageSourceUrl) is { Length: > 0 })
                .DistinctBy(row => row.ItemSlug)
                .Take(options.Value.MoveItemCount)
                .Select(row => new GameHubItem(
                    ShortName(row.ItemName),
                    DetailOf(row.VariantLabel),
                    MoversPaths.Mover(gameSlug, row, windowKey),
                    row.ImageSourceUrl,
                    formatter.FormatPrice(row.Price.Amount),
                    row.ChangePercent) { CardPriceText = formatter.FormatCardPrice(row.Price.Amount) }),
        ];
    }

    private async Task<IReadOnlyList<ItemListItemReadModel>> ReadChosenAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (!options.Value.KnownItemSlugs.TryGetValue(gameSlug, out var slugs) || slugs.Count == 0)
        {
            return [];
        }

        var list = await itemListQuery.GetAsync(
            gameSlug, null, new ItemListFilter(null, null, null) { ItemSlugs = slugs, IsFixed = true }, ItemListSort.NameAscending, new PagedRequest(1, slugs.Count), cancellationToken);
        var bySlug = (list?.Items ?? []).Where(HasPictureAndPrice).ToDictionary(item => item.Slug, StringComparer.Ordinal);
        return [.. slugs.Where(bySlug.ContainsKey).Select(slug => bySlug[slug])];
    }

    private static bool HasPictureAndPrice(ItemListItemReadModel item) =>
        item.ReferencePrice is not null && ItemDrawing.RealPicture(item.ImageSourceUrl) is { Length: > 0 };

    /// <summary>A label every item of the game has, such as "Normal quality", tells a player nothing.</summary>
    private string? DetailOf(string? variantLabel) =>
        options.Value.OrdinaryVariantLabels.Contains(variantLabel, StringComparer.Ordinal) ? null : VariantLabels.Shown(variantLabel);

    /// <summary>A change that would print as zero says nothing, and one above the limit is more often an odd offer than news.</summary>
    private decimal? Believable(decimal? change) =>
        change is { } value && Math.Abs(value) >= 0.05m && Math.Abs(value) <= options.Value.MoveMaximumChangePercent ? value : null;

    /// <summary>"★ Butterfly Knife | Fade" is read as "Butterfly Knife Fade".</summary>
    public static string ShortName(string name) => name.TrimStart('★', ' ').Replace(" | ", " ", StringComparison.Ordinal);
}
