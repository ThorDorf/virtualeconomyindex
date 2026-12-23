using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

internal sealed class CategoryHighlightsQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery) : ICategoryHighlightsQuery
{
    private const string CacheKeyPrefix = "CategoryHighlights";

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<CategoryHighlightReadModel>>> GetAsync(
        string gameSlug,
        IReadOnlyList<string> categoryPaths,
        int itemsPerCategory,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(gameSlug);
        ArgumentNullException.ThrowIfNull(categoryPaths);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(itemsPerCategory);
        if (categoryPaths.Count == 0)
        {
            return new Dictionary<string, IReadOnlyList<CategoryHighlightReadModel>>();
        }

        var rows = await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{itemsPerCategory}:{HashOf(categoryPaths)}",
            QueryCachePolicyNames.ItemList,
            [],
            async token => await ReadAsync(gameSlug, categoryPaths.ToList(), itemsPerCategory, token),
            cancellationToken) ?? [];
        return rows
            .GroupBy(row => row.CategoryPath, StringComparer.Ordinal)
            .ToDictionary(
                category => category.Key,
                category => (IReadOnlyList<CategoryHighlightReadModel>)[.. category
                    .OrderByDescending(row => row.Price)
                    .ThenBy(row => row.Slug, StringComparer.Ordinal)
                    .Select(row => new CategoryHighlightReadModel(row.Name, row.Slug, row.AttributesJson, row.Price, row.ImageSourceUrl))],
                StringComparer.Ordinal);
    }

    private Task<Row[]> ReadAsync(string gameSlug, List<string> categoryPaths, int itemsPerCategory, CancellationToken cancellationToken)
    {
        var priced =
            from item in context.Set<Item>().AsNoTracking()
            join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier
            where referencePrice.Price != null
            select new { item.CategoryIdentifier, item.Name, item.Slug, item.AttributesJson, item.ImageSourceUrl, Price = referencePrice.Price!.Value };
        return context.Set<ItemCategory>().AsNoTracking()
            .Where(category => context.Set<Game>().Any(game => game.Identifier == category.GameIdentifier && game.Slug == gameSlug) && categoryPaths.Contains(category.Path))
            .SelectMany(
                category => priced
                    .Where(item => item.CategoryIdentifier == category.Identifier)
                    .OrderByDescending(item => item.Price)
                    .ThenBy(item => item.Slug)
                    .Take(itemsPerCategory),
                (category, item) => new Row(category.Path, item.Name, item.Slug, item.AttributesJson, item.Price, item.ImageSourceUrl))
            .ToArrayAsync(cancellationToken);
    }

    private sealed record Row(string CategoryPath, string Name, string Slug, string? AttributesJson, decimal Price, string? ImageSourceUrl);

    /// <summary>Two dozen long set names together exceed the longest key the cache takes, and it would then store nothing.</summary>
    private static string HashOf(IEnumerable<string> categoryPaths) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(',', categoryPaths))));
}
