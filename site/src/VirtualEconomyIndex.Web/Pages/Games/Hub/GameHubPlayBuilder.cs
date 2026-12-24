using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;
using VirtualEconomyIndex.Web.Pages.Play.TradeOffer;

namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The games to play that ask about items of one game, each shown with other items of it.</summary>
public sealed class GameHubPlayBuilder(
    HigherOrLowerGames higherOrLowerGames,
    IOptions<OnePriceIsALieOptions> onePriceIsALieOptions,
    IOptions<TradeOfferOptions> tradeOfferOptions,
    IStringLocalizer<GameHubModel> text)
{
    public async Task<IReadOnlyList<GameHubPlayPanel>> BuildAsync(string gameSlug, IReadOnlyList<GameHubItem> knownItems, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(knownItems);

        var panels = new List<GameHubPlayPanel>();
        if ((await higherOrLowerGames.GetPlayableAsync(cancellationToken)).FirstOrDefault(game => game.GameSlug == gameSlug) is { } higherOrLower)
        {
            panels.Add(new GameHubPlayPanel(text["PlayMore"].Value, higherOrLower.Path, [.. knownItems.Take(2)]));
        }

        if (onePriceIsALieOptions.Value.Games.ContainsKey(gameSlug))
        {
            panels.Add(new GameHubPlayPanel(text["PlayLie"].Value, OnePriceIsALieModel.PagePath, [.. knownItems.Skip(2).Take(4)]));
        }

        if (tradeOfferOptions.Value.Games.ContainsKey(gameSlug))
        {
            panels.Add(new GameHubPlayPanel(text["PlayTrade"].Value, TradeOfferModel.PagePath, [.. knownItems.Skip(6).Take(2)]));
        }

        return [.. panels.Where(panel => panel.Items.Count > 1)];
    }
}
