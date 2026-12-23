using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>Reads a configured list of cards, for its page, the links to it and the sitemap.</summary>
public sealed class TradingCardListReader(IItemListQuery query, IOptions<TradingCardListOptions> options)
{
    public static string PathOf(string gameSlug, string listSlug) => $"/{gameSlug}/prices/{listSlug}/";

    /// <summary>The slugs of the lists of a game in their order; empty for a game without.</summary>
    public IReadOnlyList<string> SlugsOf(string gameSlug) => options.Value.Games.TryGetValue(gameSlug, out var lists)
        ? [.. lists.OrderBy(list => list.Value.SortOrder).Select(list => list.Key)]
        : [];

    /// <summary>The list, or null when it is not configured or holds too few cards.</summary>
    public async Task<TradingCardListContent?> ReadAsync(string gameSlug, string listSlug, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (!settings.Games.TryGetValue(gameSlug, out var lists) || !lists.TryGetValue(listSlug, out var definition))
        {
            return null;
        }

        var list = await query.GetAsync(
            gameSlug,
            null,
            new ItemListFilter(null, definition.MinimumPrice, definition.MaximumPrice)
            {
                WithoutSealedProducts = true,
                MaximumChangePercent30Days = definition.MaximumChangePercent,
                OnlyDearestOfCategory = definition.OnePerSet,
                IsFixed = true,
            },
            definition.Sort,
            new PagedRequest(1, settings.CardCount * (definition.MinimumChangedDays > 0 ? settings.ReadFactor : 1)),
            cancellationToken);
        var cards = (list?.Items ?? [])
            .Where(card => card.ReferencePrice is not null
                && (definition.Sort != ItemListSort.Change30DaysDescending || card.ChangePercent30Days > 0m)
                && CountChanges(card.Sparkline) >= definition.MinimumChangedDays)
            .Take(settings.CardCount)
            .ToList();
        return list is null || cards.Count < settings.MinimumCardCount ? null : new TradingCardListContent(list.Game, cards);
    }

    internal static int CountChanges(IReadOnlyList<SparklinePointReadModel> closes) =>
        closes.Zip(closes.Skip(1)).Count(pair => pair.First.Value != pair.Second.Value);
}

/// <summary>The cards of a list, in their order; every card has a price.</summary>
public sealed record TradingCardListContent(ItemListGameReadModel Game, IReadOnlyList<ItemListItemReadModel> Cards);
