using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>Which games can be played right now: those of the configuration that are released and have a round, in the order of the game list.</summary>
public sealed class HigherOrLowerGames(
    IGameListQuery gameListQuery,
    HigherOrLowerRoundReader roundReader,
    IOptions<HigherOrLowerOptions> options)
{
    public async Task<IReadOnlyList<HigherOrLowerPlayableGame>> GetPlayableAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var released = await gameListQuery.GetAsync(cancellationToken);
        var playable = new List<HigherOrLowerPlayableGame>();
        foreach (var game in released.Games.Where(game => settings.Games.ContainsKey(game.Slug)))
        {
            // The items of the newest round are cached, so this reads nothing on most requests.
            if (await roundReader.ReadAsync(game.Slug, null, null, cancellationToken) is { } round)
            {
                playable.Add(new HigherOrLowerPlayableGame(
                    game.Slug,
                    game.Name,
                    HigherOrLowerPaths.For(game.Slug, settings.GameSlug),
                    round.HasClosingPrices ? round.PriceDate.AddDays(1) : round.PriceDate));
            }
        }

        return playable;
    }
}
