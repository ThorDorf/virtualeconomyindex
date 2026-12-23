#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Domain.SourceHistory;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Three statements when uncached: the game, its items with a price, and the trades of those that give a profit. The coins of the spell are in the attributes of an item.</summary>
internal sealed class HighAlchemyQuery(VirtualEconomyIndexDbContext context, ICachedQuery cachedQuery, TimeProvider timeProvider) : IHighAlchemyQuery
{
    private const string CacheKeyPrefix = "HighAlchemy";

    public async Task<HighAlchemyReadModel?> GetAsync(HighAlchemyRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var gameIdentifier = await CachedGameIdentifier.ReadAsync(context, cachedQuery, request.GameSlug, cancellationToken);

        return gameIdentifier is not { Value: var identifier }
            ? null
            : await cachedQuery.GetOrCreateAsync(
                $"{CacheKeyPrefix}:{request.GameSlug}:{request.RuneName}",
                QueryCachePolicyNames.ItemList,
                [CacheTags.Prices(identifier), CacheTags.Catalogue(identifier)],
                token => ReadAsync(identifier, request, token),
                cancellationToken);
    }

    private async Task<HighAlchemyReadModel?> ReadAsync(short gameIdentifier, HighAlchemyRequest request, CancellationToken cancellationToken)
    {
        var rows = await (
                from item in context.Set<Item>().AsNoTracking()
                join price in context.Set<ReferencePrice>().AsNoTracking() on item.DefaultVariantIdentifier equals (int?)price.VariantIdentifier
                where item.GameIdentifier == gameIdentifier && price.Price > 0m && item.AttributesJson != null
                select new
                {
                    price.VariantIdentifier,
                    item.Name,
                    item.AttributesJson,
                    item.ImageSourceUrl,
                    Price = price.Price!.Value,
                    price.CalculatedAtUtc,
                    ItemPagePath = context.Set<PageIndexState>()
                        .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                        .Select(state => state.UrlPath)
                        .FirstOrDefault(),
                })
            .ToListAsync(cancellationToken);
        if (rows.Find(row => string.Equals(row.Name, request.RuneName, StringComparison.OrdinalIgnoreCase)) is not { } rune)
        {
            return null;
        }

        var profitable = rows
            .Select(row => (Row: row, Attributes: GameAttributeSerializer.Deserialize<RuneScapeItem>(row.AttributesJson)))
            .Where(entry => entry.Attributes?.HighAlchemyValue > entry.Row.Price + rune.Price)
            .ToList();
        var volumes = await ReadVolumesAsync([.. profitable.Select(entry => entry.Row.VariantIdentifier)], request, cancellationToken);
        var items = profitable
            .Select(entry => new HighAlchemyItemReadModel(
                entry.Row.Name,
                entry.Row.ItemPagePath,
                entry.Row.Price,
                entry.Attributes!.HighAlchemyValue!.Value,
                entry.Attributes.HighAlchemyValue.Value - entry.Row.Price - rune.Price,
                entry.Attributes.BuyLimit,
                volumes.TryGetValue(entry.Row.VariantIdentifier, out var volume) ? volume : null)
            {
                ImageSourceUrl = entry.Row.ImageSourceUrl,
                IsMembersOnly = entry.Attributes.IsMembersOnly,
            })
            .OrderByDescending(item => item.ProfitPerCast)
            .ThenBy(item => item.Name, StringComparer.Ordinal)
            .ToList();
        return new HighAlchemyReadModel(rune.Price, DateTime.SpecifyKind(rows.Max(row => row.CalculatedAtUtc), DateTimeKind.Utc), items)
        {
            RuneImageSourceUrl = rune.ImageSourceUrl,
        };
    }

    /// <summary>The units traded on a day by variant. Two sources of one day are not added up; the larger counts.</summary>
    private async Task<Dictionary<int, decimal>> ReadVolumesAsync(List<int> variantIdentifiers, HighAlchemyRequest request, CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var firstDate = today.AddDays(-request.VolumeWindowDays);
        var sourceNames = request.VolumeSourceNames;
        var days = await context.Set<SourcePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier)
                && sourceNames.Contains(daily.SourceName)
                && daily.PriceDate >= firstDate
                && daily.PriceDate < today
                && daily.Volume > 0)
            .GroupBy(daily => new { daily.VariantIdentifier, daily.PriceDate })
            .Select(day => new { day.Key.VariantIdentifier, Volume = day.Max(daily => daily.Volume)!.Value })
            .ToListAsync(cancellationToken);
        return days.GroupBy(day => day.VariantIdentifier).ToDictionary(group => group.Key, group => group.Average(day => (decimal)day.Volume));
    }
}
