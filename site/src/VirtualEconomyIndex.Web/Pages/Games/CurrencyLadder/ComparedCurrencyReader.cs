using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;

/// <summary>Reads what the second currency of a game costs, such as the Divine Orb of Path of Exile 2, for a page that tells its prices in both.</summary>
public sealed class ComparedCurrencyReader(IMarketMapQuery marketMapQuery, IOptions<CurrencyLadderOptions> options)
{
    /// <summary>The second currency of the game, or null when the game has none or it has no price now.</summary>
    public async Task<ComparedCurrency?> ReadAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (!options.Value.Games.TryGetValue(gameSlug, out var game))
        {
            return null;
        }

        var items = await marketMapQuery.GetAsync(gameSlug, options.Value.ItemReadCount, cancellationToken);
        return items.FirstOrDefault(item => item.Name == game.ComparedWith) is { Price.Amount: > 0m } currency
            ? new ComparedCurrency(currency.Name, game.Plurals.GetValueOrDefault(currency.Name, currency.Name), currency.Price.Amount)
            : null;
    }
}
