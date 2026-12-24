#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Writers;

internal sealed class ThisOrThatRoundStore(VirtualEconomyIndexDbContext context) : IThisOrThatRoundStore
{
    public async Task<IReadOnlyList<int>> GetNewestIdentifiersAsync(int count, CancellationToken cancellationToken) =>
        await context.Set<ThisOrThatPair>()
            .AsNoTracking()
            .Where(pair => pair.Position == 0)
            .OrderByDescending(pair => pair.RoundIdentifier)
            .Select(pair => pair.RoundIdentifier)
            .Take(count)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<ThisOrThatQuestion>> GetAsync(int roundIdentifier, CancellationToken cancellationToken)
    {
        // The Oracle provider cannot read a DATE column into DateOnly, so the parts are read.
        var pairs = await context.Set<ThisOrThatPair>()
            .AsNoTracking()
            .Where(pair => pair.RoundIdentifier == roundIdentifier)
            .OrderBy(pair => pair.Position)
            .Select(pair => new
            {
                pair.FirstVariantIdentifier,
                pair.SecondVariantIdentifier,
                pair.FirstPrice,
                pair.SecondPrice,
                pair.FirstSaleCount,
                pair.SecondSaleCount,
                pair.FirstVoteCount,
                pair.SecondVoteCount,
                pair.SalesUntil.Year,
                pair.SalesUntil.Month,
                pair.SalesUntil.Day,
            })
            .ToListAsync(cancellationToken);
        if (pairs.Count == 0)
        {
            return [];
        }

        var variantIdentifiers = pairs.SelectMany(pair => new[] { pair.FirstVariantIdentifier, pair.SecondVariantIdentifier }).ToList();
        var items = await (
                from variant in context.Set<ItemVariant>().AsNoTracking()
                where variantIdentifiers.Contains(variant.Identifier)
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                select new
                {
                    variant.Identifier,
                    variant.Label,
                    item.Name,
                    item.ImageSourceUrl,
                    GameSlug = game.Slug,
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
            .ToDictionaryAsync(item => item.Identifier, cancellationToken);

        return
        [
            .. pairs.Select(pair => new ThisOrThatQuestion(
                Side(pair.FirstVariantIdentifier, pair.FirstPrice, pair.FirstSaleCount, pair.FirstVoteCount),
                Side(pair.SecondVariantIdentifier, pair.SecondPrice, pair.SecondSaleCount, pair.SecondVoteCount),
                new DateOnly(pair.Year, pair.Month, pair.Day))),
        ];

        ThisOrThatSide Side(int variantIdentifier, decimal price, int saleCount, int voteCount)
        {
            var item = items[variantIdentifier];
            return new ThisOrThatSide(
                new HigherOrLowerItemReadModel(variantIdentifier, item.Name, item.Label, item.ImageSourceUrl, price, item.PagePath, item.CategoryPath),
                item.GameSlug,
                item.GameName,
                saleCount,
                voteCount);
        }
    }

    public async Task<bool> TryAddAsync(IReadOnlyCollection<ThisOrThatPair> pairs, CancellationToken cancellationToken)
    {
        context.Set<ThisOrThatPair>().AddRange(pairs);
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

    public Task AddVoteAsync(int roundIdentifier, int position, bool isForFirst, CancellationToken cancellationToken)
    {
        var question = context.Set<ThisOrThatPair>().Where(pair => pair.RoundIdentifier == roundIdentifier && pair.Position == position);
        return isForFirst
            ? question.ExecuteUpdateAsync(setters => setters.SetProperty(pair => pair.FirstVoteCount, pair => pair.FirstVoteCount + 1), cancellationToken)
            : question.ExecuteUpdateAsync(setters => setters.SetProperty(pair => pair.SecondVoteCount, pair => pair.SecondVoteCount + 1), cancellationToken);
    }
}
