using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemDeck;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>
/// The items that open the start page of a game: the ones every player knows, with the biggest rise and fall of the day between
/// them. Only items with a real picture are shown; a game with too few of them has no deck.
/// </summary>
public sealed class GameDeckBuilder(
    IItemListQuery itemListQuery,
    IItemPictureColour pictureColour,
    IDisplayFormatter formatter,
    IStringLocalizer<GameHubModel> text,
    IOptions<GameHubOptions> options)
{
    private const string KindSeparator = " | ";

    private const int HueStepCount = 12;
    private const int NeighbourHueStep = 5;

    /// <summary>The places of the biggest rise and the biggest fall.</summary>
    private const int RisePosition = 2;
    private const int FallPosition = 4;

    public async Task<ItemDeckContent?> BuildAsync(
        GameHubReadModel hub,
        string heading,
        IReadOnlyList<BreadcrumbItem> trail,
        int? itemCount,
        string? allItemsPath,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(hub);

        var slug = hub.Game.Slug;
        var chosen = await ReadChosenAsync(slug, cancellationToken);
        if (chosen.Count < options.Value.DeckMinimumItemCount)
        {
            var valuable = await itemListQuery.GetAsync(
                slug,
                null,
                new ItemListFilter(null, null, null) { WithoutSealedProducts = true },
                ItemListSort.MarketCapitalisationDescending,
                new PagedRequest(1, options.Value.DeckCandidateCount),
                cancellationToken);
            chosen = [.. chosen, .. (valuable?.Items ?? []).Where(HasPictureAndPrice).ExceptBy(chosen.Select(item => item.Slug), item => item.Slug)];
        }

        var items = chosen.Select(item => ToDeckItem(slug, item)).ToList();
        AddMover(items, slug, hub.Gainers, RisePosition, "DeckRise");
        AddMover(items, slug, hub.Losers, FallPosition, "DeckFall");
        if (items.Count < options.Value.DeckMinimumItemCount)
        {
            return null;
        }

        return new ItemDeckContent(
            heading,
            trail,
            itemCount is { } count ? text["DeckAction", formatter.FormatCount(count, CountContext.Table)].Value : string.Empty,
            itemCount is null ? null : allItemsPath,
            WithDifferentColours(items.Take(options.Value.DeckItemCount).ToList()));
    }

    /// <summary>Two neighbours never share a colour, so that every item stands on its own.</summary>
    private static List<ItemDeckItem> WithDifferentColours(List<ItemDeckItem> items)
    {
        for (var position = 1; position < items.Count; position++)
        {
            if (items[position].TintHue == items[position - 1].TintHue)
            {
                items[position] = items[position] with { TintHue = ((items[position].TintHue ?? 0) + NeighbourHueStep) % HueStepCount };
            }
        }

        return items;
    }

    private static bool HasPictureAndPrice(ItemListItemReadModel item) =>
        item.ReferencePrice is not null && !string.IsNullOrWhiteSpace(item.ImageSourceUrl);

    private async Task<IReadOnlyList<ItemListItemReadModel>> ReadChosenAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (!options.Value.DeckItemSlugs.TryGetValue(gameSlug, out var slugs) || slugs.Count == 0)
        {
            return [];
        }

        var list = await itemListQuery.GetAsync(
            gameSlug, null, new ItemListFilter(null, null, null) { ItemSlugs = slugs, IsFixed = true }, ItemListSort.NameAscending, new PagedRequest(1, slugs.Count), cancellationToken);
        var bySlug = (list?.Items ?? []).Where(HasPictureAndPrice).ToDictionary(item => item.Slug, StringComparer.Ordinal);
        return [.. slugs.Where(bySlug.ContainsKey).Select(slug => bySlug[slug])];
    }

    private ItemDeckItem ToDeckItem(string gameSlug, ItemListItemReadModel item)
    {
        var (kind, name) = SplitName(item.Name);
        var variant = options.Value.DeckOrdinaryVariantLabels.Contains(item.VariantLabel, StringComparer.Ordinal) ? null : VariantLabels.Shown(item.VariantLabel);
        var detail = string.Join(", ", new[] { kind, variant }.Where(part => part is not null));
        return new ItemDeckItem(
            name,
            detail.Length == 0 ? null : detail,
            ItemPageBodyBuilder.ItemPath(gameSlug, item.Slug),
            item.ImageSourceUrl!,
            pictureColour.GetHueStep(item.ImageSourceUrl, gameSlug),
            formatter.FormatPrice(item.ReferencePrice!.Amount),
            Believable(item.ChangePercent7Days),
            text["DeckWeek"].Value);
    }

    private void AddMover(List<ItemDeckItem> items, string gameSlug, IReadOnlyList<GameHubMoverReadModel> movers, int position, string labelKey)
    {
        var mover = movers.FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate.ImageSourceUrl)
            && Math.Abs(candidate.ChangePercent) >= options.Value.DeckMoverMinimumChangePercent
            && Believable(candidate.ChangePercent) is not null);
        if (mover is null || items.Count < position)
        {
            return;
        }

        var url = ItemPageBodyBuilder.ItemPath(gameSlug, mover.ItemSlug);
        items.RemoveAll(item => item.Url == url);
        var (kind, name) = SplitName(mover.ItemName);
        items.Insert(Math.Min(position, items.Count), new ItemDeckItem(
            kind is null ? name : $"{kind} {name}",
            text[labelKey].Value,
            url,
            mover.ImageSourceUrl!,
            pictureColour.GetHueStep(mover.ImageSourceUrl, gameSlug),
            formatter.FormatPrice(mover.Price.Amount),
            mover.ChangePercent,
            text["DeckDay"].Value));
    }

    /// <summary>A change that would print as zero says nothing, and one above the limit is more often a new season or an odd offer than news.</summary>
    private decimal? Believable(decimal? change) =>
        change is { } value && Math.Abs(value) >= 0.05m && Math.Abs(value) <= options.Value.RisingItemMaximumChangePercent ? value : null;

    private static (string? Kind, string Name) SplitName(string name)
    {
        var separator = name.IndexOf(KindSeparator, StringComparison.Ordinal);
        return separator < 0 ? (null, name) : (name[..separator].TrimStart('★', ' '), name[(separator + KindSeparator.Length)..]);
    }
}
