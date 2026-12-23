#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>Implementation of <see cref="ITextItemsQuery"/>: the items by their slugs, then the daily closes of all of them at once.</summary>
internal sealed class TextItemsQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery, TimeProvider timeProvider) : ITextItemsQuery
{
    private const string CacheKeyPrefix = "TextItems";

    public async Task<IReadOnlyList<TextItemReadModel>> GetAsync(IReadOnlyCollection<TextItemKey> items, int historyDays, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (items.Count == 0)
        {
            return [];
        }

        // The names of all articles together are longer than a cache key may be.
        var names = items.Select(item => $"{item.GameSlug}/{item.ItemSlug}").Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal);
        return await cachedQuery.GetOrCreateAsync(
            string.Create(CultureInfo.InvariantCulture, $"{CacheKeyPrefix}:{historyDays}:{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(',', names))))}"),
            QueryCachePolicyNames.Editorial,
            [CacheTags.Content],
            token => ReadAsync(items, historyDays, token),
            cancellationToken) ?? [];
    }

    private async Task<IReadOnlyList<TextItemReadModel>?> ReadAsync(IReadOnlyCollection<TextItemKey> items, int historyDays, CancellationToken cancellationToken)
    {
        var wanted = items.ToHashSet();
        var gameSlugs = wanted.Select(item => item.GameSlug).Distinct(StringComparer.Ordinal).ToList();
        var itemSlugs = wanted.Select(item => item.ItemSlug).Distinct(StringComparer.Ordinal).ToList();
        var rows = await (
                from item in context.Set<Item>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                where gameSlugs.Contains(game.Slug) && itemSlugs.Contains(item.Slug)
                select new
                {
                    GameSlug = game.Slug,
                    ItemSlug = item.Slug,
                    item.ImageSourceUrl,
                    item.DefaultVariantIdentifier,
                    HasPrice = context.Set<ReferencePrice>().Any(price => (int?)price.VariantIdentifier == item.DefaultVariantIdentifier),
                })
            .ToListAsync(cancellationToken);

        // Two games can have an item with the same slug, and only one of them is meant.
        var found = rows.Where(row => wanted.Contains(new TextItemKey(row.GameSlug, row.ItemSlug))).ToList();
        var priced = found.Where(row => row.HasPrice).Select(row => row.DefaultVariantIdentifier!.Value).ToList();
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var closes = await DailyCloses.ReadAsync(context, priced, today.AddDays(1 - historyDays), today, cancellationToken);
        return [.. found.Select(row => new TextItemReadModel(
            new TextItemKey(row.GameSlug, row.ItemSlug),
            row.ImageSourceUrl,
            row is { HasPrice: true, DefaultVariantIdentifier: { } variant } ? [.. closes[variant]] : []))];
    }
}
