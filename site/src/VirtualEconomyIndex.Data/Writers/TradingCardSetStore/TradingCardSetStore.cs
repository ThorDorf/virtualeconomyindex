#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Writers;

internal sealed class TradingCardSetStore(VirtualEconomyIndexDbContext context) : ITradingCardSetStore
{
    public async Task<TradingCardSetReadModel?> GetAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken)
    {
        var row = await (
                from set in context.Set<TradingCardSet>().AsNoTracking()
                join category in context.Set<ItemCategory>().AsNoTracking() on set.CategoryIdentifier equals category.Identifier
                join game in context.Set<Game>().AsNoTracking() on category.GameIdentifier equals game.Identifier
                where game.Slug == gameSlug && category.Path == categoryPath
                select new { category.Name, Set = set })
            .SingleOrDefaultAsync(cancellationToken);
        return row is null ? null : new TradingCardSetReadModel(row.Name, GameAttributeSerializer.Deserialize<List<TradingCardSetCard>>(row.Set.Cards) ?? [], row.Set);
    }

    public async Task<DateOnly?> GetReleasedOnAsync(string gameSlug, string categoryPath, CancellationToken cancellationToken) => await (
            from set in context.Set<TradingCardSet>().AsNoTracking()
            join category in context.Set<ItemCategory>().AsNoTracking() on set.CategoryIdentifier equals category.Identifier
            join game in context.Set<Game>().AsNoTracking() on category.GameIdentifier equals game.Identifier
            where game.Slug == gameSlug && category.Path == categoryPath
            select (DateOnly?)set.ReleasedOn)
        .SingleOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<TradingCardSetSummary>> GetSummariesAsync(string gameSlug, CancellationToken cancellationToken) => await (
            from set in context.Set<TradingCardSet>().AsNoTracking()
            join category in context.Set<ItemCategory>().AsNoTracking() on set.CategoryIdentifier equals category.Identifier
            join game in context.Set<Game>().AsNoTracking() on category.GameIdentifier equals game.Identifier
            where game.Slug == gameSlug && set.TopProductIdentifier != 0
            orderby set.ReleasedOn descending, category.Identifier
            select new TradingCardSetSummary(category.Name, category.Path, set.CardCount, set.TotalPrice, set.TopProductIdentifier))
        .ToListAsync(cancellationToken);

    public async Task SaveAsync(string gameSlug, IReadOnlyDictionary<string, TradingCardSet> setsByName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(setsByName);

        // The stored cards are not read: together they are some megabytes. A row from before the totals were stored has no card count.
        var categories = await (
                from category in context.Set<ItemCategory>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on category.GameIdentifier equals game.Identifier
                where game.Slug == gameSlug && category.ParentCategoryIdentifier == null
                select new
                {
                    category.Identifier,
                    category.Name,
                    Stored = context.Set<TradingCardSet>()
                        .Where(set => set.CategoryIdentifier == category.Identifier)
                        .Select(set => new { set.PricedAtUtc, set.CardCount })
                        .FirstOrDefault(),
                })
            .ToListAsync(cancellationToken);
        foreach (var category in categories)
        {
            if (!setsByName.TryGetValue(category.Name, out var set)
                || (category.Stored is { CardCount: > 0 } stored && Math.Abs((stored.PricedAtUtc - set.PricedAtUtc).TotalSeconds) <= 1))
            {
                continue;
            }

            set.CategoryIdentifier = category.Identifier;
            context.Entry(set).State = category.Stored is null ? EntityState.Added : EntityState.Modified;
            await context.SaveChangesAsync(cancellationToken);
            context.Entry(set).State = EntityState.Detached;
        }
    }
}
