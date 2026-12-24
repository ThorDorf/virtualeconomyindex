#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Writers;

internal sealed class OnePriceIsALieRoundStore(VirtualEconomyIndexDbContext context) : IOnePriceIsALieRoundStore
{
    public async Task<IReadOnlyList<int>> GetNewestIdentifiersAsync(int count, CancellationToken cancellationToken) =>
        await context.Set<OnePriceIsALieItem>()
            .AsNoTracking()
            .Where(item => item.Position == 0 && item.Slot == 0)
            .OrderByDescending(item => item.RoundIdentifier)
            .Select(item => item.RoundIdentifier)
            .Take(count)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<IReadOnlyList<OnePriceIsALieChoice>>> GetAsync(int roundIdentifier, CancellationToken cancellationToken)
    {
        var choices = await (
                from drawn in context.Set<OnePriceIsALieItem>().AsNoTracking()
                where drawn.RoundIdentifier == roundIdentifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on drawn.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                orderby drawn.Position, drawn.Slot
                select new
                {
                    drawn.Position,
                    drawn.VariantIdentifier,
                    drawn.Price,
                    drawn.ShownPrice,
                    drawn.VoteCount,
                    variant.Label,
                    item.Name,
                    item.ImageSourceUrl,
                    GameName = game.Name,
                    CurrencyCode = context.Set<Currency>()
                        .Where(currency => currency.Identifier == game.NativeCurrencyIdentifier)
                        .Select(currency => currency.Code)
                        .FirstOrDefault(),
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

        return
        [
            .. choices.GroupBy(choice => choice.Position).Select(question => question
                .Select(choice => new OnePriceIsALieChoice(
                    new HigherOrLowerItemReadModel(choice.VariantIdentifier, choice.Name, choice.Label, choice.ImageSourceUrl, choice.Price, choice.PagePath, choice.CategoryPath),
                    choice.GameName,
                    choice.CurrencyCode,
                    choice.ShownPrice,
                    choice.VoteCount))
                .ToList()),
        ];
    }

    public async Task<bool> TryAddAsync(IReadOnlyCollection<OnePriceIsALieItem> items, CancellationToken cancellationToken)
    {
        context.Set<OnePriceIsALieItem>().AddRange(items);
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

    public Task AddVoteAsync(int roundIdentifier, int position, int slot, CancellationToken cancellationToken) =>
        context.Set<OnePriceIsALieItem>()
            .Where(item => item.RoundIdentifier == roundIdentifier && item.Position == position && item.Slot == slot)
            .ExecuteUpdateAsync(setters => setters.SetProperty(item => item.VoteCount, item => item.VoteCount + 1), cancellationToken);
}
