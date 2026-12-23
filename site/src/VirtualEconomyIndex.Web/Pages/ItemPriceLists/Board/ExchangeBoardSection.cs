using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;

/// <summary>The top of the exchange board on the page of the game, right below its opening.</summary>
public sealed class ExchangeBoardSection(
    ItemPriceListReader reader,
    ExchangeBoardBuilder builder,
    IOptions<ItemPriceListOptions> options) : IPageSection<GameHubContext>
{
    public int Order => 100;

    public string PartialPath => "~/Pages/ItemPriceLists/Board/_ExchangeBoard.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = context.Hub.Game.Slug;
        return builder.FindListSlug(gameSlug) is { } listSlug
            && await reader.ReadAsync(gameSlug, listSlug, cancellationToken) is { } list
                && builder.Build(gameSlug, listSlug, list, options.Value.BoardExcerptItems) is { } board
                ? board with { UpdatedAtUtc = list.LastDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc) }
                : null;
    }
}
