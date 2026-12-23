using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PriceLists;

/// <summary>
/// Where to go next from an item of a game with price lists (task EXP-010): the big items of the list the item is on, or of the
/// most traded items when it is on none, and links to every list. The hub of the game shows the same. A list that takes too long or has no prices is left out.
/// </summary>
public sealed partial class PriceListsSection(
    ItemPriceListReader reader,
    IOptions<ItemPriceListOptions> options,
    IOptions<ItemPageOptions> itemPageOptions,
    IItemPictureColour pictureColour,
    IStringLocalizer<ItemPriceListModel> text,
    IStringLocalizer<PriceListsSection> sectionText,
    TimeProvider timeProvider,
    ILogger<PriceListsSection> logger) : IPageSection<ItemPageContext>, IPageSection<GameHubContext>
{
    private const int MaximumItems = 3;

    public int Order => 1150;

    int IPageSection<GameHubContext>.Order => 500;

    public string PartialPath => "~/Pages/Items/PriceLists/_PriceLists.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        return await BuildAsync(context.Item.Game.Slug, context.Item.Item.Name, cancellationToken);
    }

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        // A game with one list ranked by value has it as the exchange board at the top of its hub.
        var lists = options.Value.Games.GetValueOrDefault(context.Hub.Game.Slug)?.Lists;
        return lists is { Count: 1 } && lists.Values.Single().IsRankedByValue
            ? null
            : await BuildAsync(context.Hub.Game.Slug, null, cancellationToken);
    }

    private async Task<PriceListsSectionModel?> BuildAsync(string gameSlug, string? name, CancellationToken cancellationToken)
    {
        if (!options.Value.Games.TryGetValue(gameSlug, out var game) || game.Lists.Count == 0)
        {
            return null;
        }

        var lists = game.Lists
            .OrderByDescending(list => name is not null && list.Value.Contains(name))
            .ThenBy(list => list.Value.SortOrder)
            .Select(list => list.Key)
            .ToList();
        var list = await ReadWithinLimitAsync(gameSlug, lists[0], cancellationToken);
        var items = (list?.Rows ?? [])
            .Where(row => row.UrlPath is not null && row.Closes.Count > 1 && !string.Equals(row.Name, name, StringComparison.OrdinalIgnoreCase))
            .Take(MaximumItems)
            .Select(row => new ItemGraphTileContent(
                row.Name,
                row.UrlPath!,
                row.ImageSourceUrl,
                pictureColour.GetHueStep(row.ImageSourceUrl, gameSlug) ?? (itemPageOptions.Value.GameTints.TryGetValue(gameSlug, out var tint) ? tint : null),
                Price: row.Price,
                ChangePercent: row.ChangeWindowPercent,
                DailyCloses: [.. row.Closes.Select(close => close.Price)]))
            .ToList();

        var links = lists.Select(slug => new ChoiceItem(text.ForGame(slug + ".LinkText", gameSlug), ItemPriceListReader.PathOf(gameSlug, slug))).ToList();
        return new PriceListsSectionModel(
            items.Count > 0 ? links[0].Text : sectionText["HeadingWithoutItems"].Value,
            text.ForGame("ItemPageNote", gameSlug),
            items,
            text.ForGame("OtherListsHeading", gameSlug),
            links.Count > 1 ? links : [],
            list is { Rows.Count: > 0 } ? links[0] : null);
    }

    private async Task<ItemPriceListReadModel?> ReadWithinLimitAsync(string gameSlug, string listSlug, CancellationToken cancellationToken)
    {
        using var timeLimit = new CancellationTokenSource(TimeSpan.FromMilliseconds(options.Value.ItemPageTimeLimitMilliseconds), timeProvider);
        using var either = CancellationTokenSource.CreateLinkedTokenSource(timeLimit.Token, cancellationToken);
        try
        {
            return await reader.ReadAsync(gameSlug, listSlug, either.Token);
        }
        catch (Exception exception) when (timeLimit.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            LogTooSlow(logger, exception, gameSlug, listSlug);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The price list {GameSlug}/{ListSlug} took too long for an item page and was left out.")]
    private static partial void LogTooSlow(ILogger logger, Exception exception, string gameSlug, string listSlug);
}
