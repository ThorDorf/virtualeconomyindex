#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Writers;

internal sealed class TradingCardSetStore(VirtualEconomyIndexDbContext context) : ITradingCardSetStore
{
    public async Task<IReadOnlyList<TradingCardSetReadModel>> GetAllAsync(string gameSlug, CancellationToken cancellationToken)
    {
        var rows = await (
                from set in context.Set<TradingCardSet>().AsNoTracking()
                join category in context.Set<ItemCategory>().AsNoTracking() on set.CategoryIdentifier equals category.Identifier
                join game in context.Set<Game>().AsNoTracking() on category.GameIdentifier equals game.Identifier
                where game.Slug == gameSlug
                orderby set.ReleasedOn descending, category.Identifier
                select new { category.Name, category.Path, Set = set })
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => new TradingCardSetReadModel(
            row.Name,
            row.Path,
            GameAttributeSerializer.Deserialize<List<TradingCardSetCard>>(row.Set.Cards) ?? [],
            row.Set))];
    }

    public async Task<int> SaveAsync(string gameSlug, IReadOnlyDictionary<string, TradingCardSet> setsByName, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(setsByName);

        var names = setsByName.Keys.ToList();
        var categories = await (
                from category in context.Set<ItemCategory>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on category.GameIdentifier equals game.Identifier
                where game.Slug == gameSlug && category.ParentCategoryIdentifier == null && names.Contains(category.Name)
                select new { category.Identifier, category.Name })
            .ToListAsync(cancellationToken);
        var identifiers = categories.Select(category => category.Identifier).ToList();
        var stored = await context.Set<TradingCardSet>()
            .Where(set => identifiers.Contains(set.CategoryIdentifier))
            .ToDictionaryAsync(set => set.CategoryIdentifier, cancellationToken);
        foreach (var category in categories)
        {
            var set = setsByName[category.Name];
            set.CategoryIdentifier = category.Identifier;
            if (stored.TryGetValue(category.Identifier, out var row))
            {
                context.Entry(row).CurrentValues.SetValues(set);
            }
            else
            {
                context.Set<TradingCardSet>().Add(set);
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        return categories.Count;
    }
}
