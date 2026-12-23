#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Pricing;

internal sealed class WeeklyMovesQuery(VirtualEconomyIndexDbContext context) : IWeeklyMovesQuery
{
    public async Task<IReadOnlyList<WeeklyMoveReadModel>> GetAsync(DateTime calculatedSinceUtc, CancellationToken cancellationToken)
    {
        var rows = await (
                from mover in context.Set<MoversSnapshot>().AsNoTracking()
                where mover.WindowKey == MoversWindowKeys.Days7 && mover.CalculatedAtUtc >= calculatedSinceUtc
                join game in context.Set<Game>().AsNoTracking() on mover.GameIdentifier equals game.Identifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on mover.VariantIdentifier equals variant.Identifier
                join item in context.Set<Item>().AsNoTracking() on variant.ItemIdentifier equals item.Identifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking() on variant.Identifier equals referencePrice.VariantIdentifier
                from itemPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                from container in context.Set<Container>().AsNoTracking()
                    .Where(candidate => candidate.ItemIdentifier == item.Identifier)
                    .DefaultIfEmpty()
                from containerPage in context.Set<PageIndexState>().AsNoTracking()
                    .Where(state => state.PageType == PageType.Container && state.EntityIdentifier == container.Identifier && state.State != IndexState.Hidden)
                    .DefaultIfEmpty()
                where game.IsReleased && item.ImageSourceUrl != null && (itemPage.UrlPath != null || containerPage.UrlPath != null)
                orderby game.SortOrder, mover.Direction, mover.Position
                select new
                {
                    GameSlug = game.Slug,
                    GameName = game.ShortName,
                    CurrencyCode = context.Set<Currency>().Where(currency => currency.Identifier == game.NativeCurrencyIdentifier).Select(currency => currency.Code).FirstOrDefault(),
                    ItemName = item.Name,
                    variant.Label,
                    HasOtherVersions = context.Set<ItemVariant>().Any(other => other.ItemIdentifier == item.Identifier && other.Identifier != variant.Identifier),
                    VersionSlug = variant.Slug,
                    ContainerPath = containerPage.UrlPath,
                    ItemPath = itemPage.UrlPath,
                    ImageSourceUrl = item.ImageSourceUrl!,
                    mover.Direction,
                    mover.Price,
                    mover.ChangePercent,
                    referencePrice.ListedValue,
                })
            .ToListAsync(cancellationToken);

        return rows
            .Where(row => ItemDrawing.RealPicture(row.ImageSourceUrl) is not null)
            .DistinctBy(row => row.ContainerPath ?? row.ItemPath)
            .Select(row => new WeeklyMoveReadModel(
                row.GameSlug,
                row.GameName,
                row.CurrencyCode ?? CurrencyCode.UnitedStatesDollar.Value,
                row.ItemName,
                row.HasOtherVersions ? row.Label : null,
                row.ContainerPath ?? (row.HasOtherVersions ? row.ItemPath + row.VersionSlug + "/" : row.ItemPath!),
                row.ImageSourceUrl,
                row.Direction,
                row.Price,
                row.ChangePercent,
                row.ListedValue))
            .ToList();
    }
}
