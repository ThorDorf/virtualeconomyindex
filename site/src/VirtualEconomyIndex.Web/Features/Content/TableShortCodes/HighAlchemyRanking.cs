using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>
/// The items High Level Alchemy earns the most with until the buy limit starts again, the best first. An item that is hardly traded
/// is left out: a high profit per cast is worth nothing when nobody sells the item. So is one with a
/// profit too good to be true.
/// </summary>
public sealed class HighAlchemyRanking(IHighAlchemyQuery query, IOptions<ItemPriceListOptions> listOptions, IOptions<TableShortCodeOptions> tableOptions)
{
    /// <summary>The ranking, or null for a game without the spell or without a price for its rune.</summary>
    public async Task<HighAlchemyRankingResult?> GetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if (!tableOptions.Value.HighAlchemy.TryGetValue(gameSlug, out var rules) || !listOptions.Value.Games.TryGetValue(gameSlug, out var lists))
        {
            return null;
        }

        var alchemy = await query.GetAsync(
            new HighAlchemyRequest(gameSlug, rules.RuneName, [.. lists.VolumeSourceNames], listOptions.Value.VolumeWindowDays), cancellationToken);
        var maximumCasts = rules.CastsPerHour * rules.BuyLimitHours;
        return alchemy is null
            ? null
            : new HighAlchemyRankingResult(
                alchemy,
                rules,
                [.. alchemy.Items
                    .Where(item => item.BuyLimit > 0 && item.ProfitPerCast <= item.Price * rules.MaximumProfitPercent / 100m)
                    .Select(item => new HighAlchemyRankingEntry(item, Math.Min(item.BuyLimit!.Value, maximumCasts)))
                    .Where(entry => entry.Item.DailyVolume >= entry.Casts)
                    .OrderByDescending(entry => entry.Item.ProfitPerCast * entry.Casts)]);
    }
}

public sealed record HighAlchemyRankingResult(HighAlchemyReadModel Alchemy, HighAlchemyOptions Rules, IReadOnlyList<HighAlchemyRankingEntry> Entries);

/// <param name="Item">The item and what the spell gives for it.</param>
/// <param name="Casts">How many casts are possible until the buy limit starts again.</param>
public sealed record HighAlchemyRankingEntry(HighAlchemyItemReadModel Item, int Casts);
