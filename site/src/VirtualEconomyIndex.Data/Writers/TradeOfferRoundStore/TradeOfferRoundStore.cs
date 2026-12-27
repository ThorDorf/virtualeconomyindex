#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Writers;

internal sealed class TradeOfferRoundStore(VirtualEconomyIndexDbContext context) : ITradeOfferRoundStore
{
    public async Task<IReadOnlyList<int>> GetNewestIdentifiersAsync(int count, CancellationToken cancellationToken) =>
        await context.Set<TradeOfferItem>()
            .AsNoTracking()
            .Where(item => item.Position == 0 && !item.IsReceived && item.Slot == 0)
            .OrderByDescending(item => item.RoundIdentifier)
            .Select(item => item.RoundIdentifier)
            .Take(count)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TradeOfferQuestion>> GetAsync(int roundIdentifier, CancellationToken cancellationToken)
    {
        var choices = await (
                from drawn in context.Set<TradeOfferItem>().AsNoTracking()
                where drawn.RoundIdentifier == roundIdentifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on drawn.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                orderby drawn.Position, drawn.IsReceived, drawn.Slot
                select new
                {
                    drawn.Position,
                    drawn.IsReceived,
                    drawn.VariantIdentifier,
                    drawn.Price,
                    drawn.VoteCount,
                    variant.Label,
                    item.Name,
                    item.ImageSourceUrl,
                    GameName = game.Name,
                    PagePath = context.Set<PageIndexState>()
                        .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                        .Select(state => state.UrlPath)
                        .FirstOrDefault(),
                    CategoryPath = context.Set<ItemCategory>()
                        .Where(category => category.Identifier == item.CategoryIdentifier)
                        .Select(category => category.Path)
                        .FirstOrDefault(),
                })
            .ToListAsync(cancellationToken);

        return [.. choices.GroupBy(choice => choice.Position).Select(offer => new TradeOfferQuestion(Side(offer.Key, isReceived: false), Side(offer.Key, isReceived: true)))];

        TradeOfferSide Side(short position, bool isReceived)
        {
            var side = choices.Where(choice => choice.Position == position && choice.IsReceived == isReceived).ToList();
            return new TradeOfferSide(
                [.. side.Select(choice => new TradeOfferEntry(
                    new HigherOrLowerItemReadModel(choice.VariantIdentifier, choice.Name, choice.Label, choice.ImageSourceUrl, choice.Price, choice.PagePath, choice.CategoryPath),
                    choice.GameName))],
                side.Sum(choice => choice.VoteCount));
        }
    }

    public async Task<bool> TryAddAsync(IReadOnlyCollection<TradeOfferItem> items, CancellationToken cancellationToken)
    {
        context.Set<TradeOfferItem>().AddRange(items);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException)
        {
            // Two visitors opened the first page of the day at the same moment. Any other cause shows when the round is read again.
            context.ChangeTracker.Clear();
            return false;
        }
    }

    public Task AddVoteAsync(int roundIdentifier, int position, bool isAccepted, CancellationToken cancellationToken) =>
        context.Set<TradeOfferItem>()
            .Where(item => item.RoundIdentifier == roundIdentifier && item.Position == position && item.IsReceived == isAccepted && item.Slot == 0)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.VoteCount, item => item.VoteCount + 1), cancellationToken);
}
