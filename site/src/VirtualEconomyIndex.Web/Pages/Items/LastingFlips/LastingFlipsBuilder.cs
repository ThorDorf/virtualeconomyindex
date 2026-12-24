using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Board;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

namespace VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

/// <summary>Prepares the list of flips that held. It stands below the most traded items, whole on their page and as an excerpt on the page of the game.</summary>
public sealed class LastingFlipsBuilder(
    LastingFlipsFeed feed,
    ExchangeBoardBuilder boardBuilder,
    IDisplayFormatter formatter,
    IOptions<LastingFlipsOptions> options,
    IOptions<ItemPriceListOptions> listOptions)
{
    /// <summary>The place of the list on its page.</summary>
    public const string Anchor = "flips";

    /// <summary>The address of the whole list, or null for a game without one.</summary>
    public string? PathOf(string gameSlug) =>
        options.Value.Games.ContainsKey(gameSlug) && boardBuilder.FindListSlug(gameSlug) is { } listSlug ? ItemPriceListReader.PathOf(gameSlug, listSlug) + "#" + Anchor : null;

    /// <summary>The list, or null for another game or while no profit held.</summary>
    public async Task<LastingFlipsContent?> BuildAsync(string gameSlug, bool isExcerpt, CancellationToken cancellationToken)
    {
        if (PathOf(gameSlug) is not { } path || await feed.GetAsync(gameSlug, cancellationToken) is not { Listed.Count: > 0 } snapshot)
        {
            return null;
        }

        return new LastingFlipsContent(
            [.. snapshot.Listed.Take(isExcerpt ? options.Value.ExcerptCount : options.Value.ListedCount).Select(flip => new LastingFlipsRow(flip, FlipHours.Of(flip.Record, snapshot.EndUtc, formatter)))],
            snapshot.EndUtc.ToString("HH:mm", CultureInfo.InvariantCulture) + " UTC",
            options.Value.MinimumProfitableHours,
            isExcerpt ? path : null,
            listOptions.Value.Games[gameSlug].Tint);
    }
}
