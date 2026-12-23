using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>The lists of cards on the hub of the game: each a small fan of its first cards. Null for a game without lists.</summary>
public sealed class TradingCardListsSection(
    TradingCardListReader reader,
    IOptions<TradingCardListOptions> options,
    TradingCardFactory tradingCards,
    IStringLocalizer<TradingCardListModel> text) : IPageSection<GameHubContext>
{
    private const int FanCardCount = 3;

    public int Order => 350;

    public string PartialPath => "~/Pages/TradingCardLists/List/_TradingCardLists.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var gameSlug = context.Hub.Game.Slug;
        var tiles = new List<TradingCardListTile>();
        foreach (var listSlug in options.Value.SlugsOf(gameSlug))
        {
            if (await reader.ReadAsync(gameSlug, listSlug, cancellationToken) is not { } list)
            {
                continue;
            }

            var cards = list.Cards.Select(card => tradingCards.Create(gameSlug, card.AttributesJson, [])).OfType<TradingCardContent>().Take(FanCardCount).ToList();
            if (cards.Count > 0)
            {
                tiles.Add(new TradingCardListTile(text[listSlug + ".Choice"].Value, text[listSlug + ".TileNote"].Value, options.Value.PathOf(gameSlug, listSlug), cards));
            }
        }

        return tiles.Count == 0 ? null : new TradingCardListsSectionModel(text["SectionHeading"].Value, tiles);
    }
}

/// <summary>The model of <c>_TradingCardLists.cshtml</c>.</summary>
public sealed record TradingCardListsSectionModel(string Heading, IReadOnlyList<TradingCardListTile> Tiles);

/// <summary>One list on the hub.</summary>
public sealed record TradingCardListTile(string Name, string Note, string Path, IReadOnlyList<TradingCardContent> Cards);
