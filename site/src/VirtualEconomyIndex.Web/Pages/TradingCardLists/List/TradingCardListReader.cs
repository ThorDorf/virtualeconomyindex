using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Web.Pages.TradingCardLists.List;

/// <summary>Reads a configured list of cards, for its page, the links to it and the sitemap.</summary>
public sealed class TradingCardListReader(IItemListQuery query, PriceConfirmationRule confirmationRule, IOptions<TradingCardListOptions> options)
{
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
                OnlyDearestOfCategory = definition.OnePerSet,
                IsFixed = true,
            },
            definition.Sort,
            new PagedRequest(1, settings.CardCount * settings.ReadFactor),
            cancellationToken);
        var cards = (list?.Items ?? [])
            .Where(card => card.ReferencePrice is not null
                && (definition.Sort != ItemListSort.Change30DaysDescending || card.ChangePercent30Days > 0m)
                && !confirmationRule.HasJump([.. card.Sparkline.Select(point => point.Value), card.ReferencePrice.Amount]))
            .Take(settings.CardCount)
            .ToList();
        return list is null || cards.Count < settings.MinimumCardCount ? null : new TradingCardListContent(list.Game, cards);
    }
}

/// <summary>The cards of a list, in their order; every card has a price.</summary>
public sealed record TradingCardListContent(ItemListGameReadModel Game, IReadOnlyList<ItemListItemReadModel> Cards);
