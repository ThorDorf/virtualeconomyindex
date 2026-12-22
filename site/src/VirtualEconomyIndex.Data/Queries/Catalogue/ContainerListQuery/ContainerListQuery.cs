using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads one page of the container list in at most 4 statements: the game (cached on its own, so the read model can carry its
/// cache tags), the count, the page with the reference price and the newest valuation of each container, and the sparklines.
/// </summary>
/// <remarks>
/// The newest valuation of a container is its <c>container_valuation_daily</c> row with the greatest date, found by the
/// primary key <c>(container_identifier, valuation_date)</c>.
/// </remarks>
internal sealed class ContainerListQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider) : IContainerListQuery
{
    internal const int SparklineDays = 30;

    private const string CacheKeyPrefix = "ContainerList";
    private const string ScopeCacheKeyPrefix = "ContainerListScope";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<ContainerListReadModel?> GetAsync(
        string gameSlug,
        ContainerType? containerType,
        ContainerListSort sort,
        PagedRequest page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(page);

        var scope = await cachedQuery.GetOrCreateAsync(
            $"{ScopeCacheKeyPrefix}:{gameSlug}",
            QueryCachePolicyNames.ItemList,
            [],
            token => ReadScopeAsync(gameSlug, token),
            cancellationToken);

        if (scope is null)
        {
            return null;
        }

        var cacheKey = string.Create(
            CultureInfo.InvariantCulture,
            $"{CacheKeyPrefix}:{gameSlug}:{containerType}:{sort}:{page.PageNumber}:{page.PageSize}");

        return await cachedQuery.GetOrCreateAsync(
            cacheKey,
            QueryCachePolicyNames.ItemList,
            [CacheTags.Prices(scope.GameIdentifier), CacheTags.Catalogue(scope.GameIdentifier)],
            token => ReadAsync(scope, containerType, sort, page, token),
            cancellationToken);
    }

    private async Task<ContainerListScope?> ReadScopeAsync(string gameSlug, CancellationToken cancellationToken) =>
        await context.Set<Game>()
            .AsNoTracking()
            .Where(game => game.Slug == gameSlug)
            .Select(game => new ContainerListScope(game.Identifier, game.Slug, game.Name, game.ShortName))
            .FirstOrDefaultAsync(cancellationToken);

    private async Task<ContainerListReadModel?> ReadAsync(
        ContainerListScope scope,
        ContainerType? containerType,
        ContainerListSort sort,
        PagedRequest page,
        CancellationToken cancellationToken)
    {
        var gameIdentifier = scope.GameIdentifier;
        var totalCount = await context.Set<Container>()
            .AsNoTracking()
            .CountAsync(container => container.Item!.GameIdentifier == gameIdentifier && (containerType == null || container.ContainerType == containerType), cancellationToken);

        var rows = totalCount == 0 || page.Offset >= totalCount
            ? []
            : await Order(Project(gameIdentifier, containerType), sort).Skip(page.Offset).Take(page.PageSize).ToListAsync(cancellationToken);

        var sparklines = await ReadSparklinesAsync(rows, cancellationToken);

        return new ContainerListReadModel(
            new ContainerListGameReadModel(scope.GameIdentifier, scope.GameSlug, scope.GameName, scope.GameShortName),
            rows.Select(row => ToContainer(row, sparklines)).ToList(),
            totalCount);
    }

    private IQueryable<ContainerListRow> Project(short gameIdentifier, ContainerType? containerType) =>
        from container in context.Set<Container>().AsNoTracking()
        join item in context.Set<Item>().AsNoTracking() on container.ItemIdentifier equals item.Identifier
        join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
            on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
        from referencePrice in referencePrices.DefaultIfEmpty()
        join valuation in context.Set<ContainerValuationDaily>().AsNoTracking()
            on new
            {
                ContainerIdentifier = container.Identifier,
                ValuationDate = (DateOnly?)context.Set<ContainerValuationDaily>()
                    .Where(newest => newest.ContainerIdentifier == container.Identifier)
                    .Max(newest => (DateOnly?)newest.ValuationDate),
            }
            equals new { valuation.ContainerIdentifier, ValuationDate = (DateOnly?)valuation.ValuationDate } into valuations
        from valuation in valuations.DefaultIfEmpty()
        where item.GameIdentifier == gameIdentifier && (containerType == null || container.ContainerType == containerType)
        select new ContainerListRow
        {
            ContainerIdentifier = container.Identifier,
            ContainerType = container.ContainerType,
            ItemName = item.Name,
            Slug = item.Slug,
            ImageFileName = item.ImageFileName,
            ImageSourceUrl = item.ImageSourceUrl,
            ReleasedOnYear = (int?)item.ReleasedOn!.Value.Year,
            ReleasedOnMonth = (int?)item.ReleasedOn!.Value.Month,
            ReleasedOnDay = (int?)item.ReleasedOn!.Value.Day,
            Status = item.Status,
            DefaultVariantIdentifier = item.DefaultVariantIdentifier,
            ReferencePrice = referencePrice.Price,
            CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
            ChangePercent7Days = referencePrice.ChangePercent7Days,
            ChangePercent30Days = referencePrice.ChangePercent30Days,
            TotalQuantity = (int?)referencePrice.TotalQuantity,
            ExpectedValue = (decimal?)valuation.ExpectedValue,
            OpeningCost = (decimal?)valuation.OpeningCost,
            ReturnRatio = (decimal?)valuation.ReturnRatio,
            ValuationYear = (int?)valuation.ValuationDate.Year,
            ValuationMonth = (int?)valuation.ValuationDate.Month,
            ValuationDay = (int?)valuation.ValuationDate.Day,
        };

    /// <summary>Orders with containers lacking the sorted figure last (except by name), ties by name and then slug.</summary>
    private static IOrderedQueryable<ContainerListRow> Order(IQueryable<ContainerListRow> rows, ContainerListSort sort) => sort switch
    {
        ContainerListSort.ReleasedOnDescending => rows
            .OrderByDescending(row => row.ReleasedOnYear).ThenByDescending(row => row.ReleasedOnMonth).ThenByDescending(row => row.ReleasedOnDay)
            .ThenBy(row => row.ItemName).ThenBy(row => row.Slug),
        ContainerListSort.NameAscending => rows
            .OrderBy(row => row.ItemName).ThenBy(row => row.Slug),
        ContainerListSort.PriceDescending => rows
            .OrderBy(row => row.ReferencePrice == null).ThenByDescending(row => row.ReferencePrice)
            .ThenBy(row => row.ItemName).ThenBy(row => row.Slug),
        ContainerListSort.ReturnRatioDescending => rows
            .OrderBy(row => row.ReturnRatio == null).ThenByDescending(row => row.ReturnRatio)
            .ThenBy(row => row.ItemName).ThenBy(row => row.Slug),
        _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, "Unknown container list sort."),
    };

    /// <summary>The last <see cref="SparklineDays"/> daily closes of each default variant of the page, by primary key.</summary>
    private async Task<Dictionary<int, List<SparklinePointReadModel>>> ReadSparklinesAsync(
        List<ContainerListRow> rows,
        CancellationToken cancellationToken)
    {
        var variantIdentifiers = rows
            .Where(row => row.DefaultVariantIdentifier.HasValue)
            .Select(row => row.DefaultVariantIdentifier!.Value)
            .Distinct()
            .ToList();

        var sparklines = new Dictionary<int, List<SparklinePointReadModel>>();
        if (variantIdentifiers.Count == 0)
        {
            return sparklines;
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var firstDate = today.AddDays(1 - SparklineDays);

        var points = await context.Set<ReferencePriceDaily>()
            .AsNoTracking()
            .Where(daily => variantIdentifiers.Contains(daily.VariantIdentifier)
                && daily.ClosePrice != null
                && daily.PriceDate >= firstDate)
            .OrderBy(daily => daily.VariantIdentifier)
            .ThenBy(daily => daily.PriceDate)
            .Select(daily => new ContainerListSparklineRow
            {
                VariantIdentifier = daily.VariantIdentifier,
                Year = daily.PriceDate.Year,
                Month = daily.PriceDate.Month,
                Day = daily.PriceDate.Day,
                ClosePrice = daily.ClosePrice!.Value,
            })
            .ToListAsync(cancellationToken);

        foreach (var point in points)
        {
            if (!sparklines.TryGetValue(point.VariantIdentifier, out var list))
            {
                list = [];
                sparklines[point.VariantIdentifier] = list;
            }

            list.Add(new SparklinePointReadModel(new DateOnly(point.Year, point.Month, point.Day), point.ClosePrice));
        }

        return sparklines;
    }

    private static ContainerListContainerReadModel ToContainer(ContainerListRow row, Dictionary<int, List<SparklinePointReadModel>> sparklines)
    {
        PriceReadModel? referencePrice = row is { ReferencePrice: { } amount, CalculatedAtUtc: { } calculatedAtUtc }
            ? new PriceReadModel(amount, ReferenceCurrencyCode, null, null, DateTime.SpecifyKind(calculatedAtUtc, DateTimeKind.Utc))
            : null;

        IReadOnlyList<SparklinePointReadModel> sparkline =
            row.DefaultVariantIdentifier is { } variantIdentifier && sparklines.TryGetValue(variantIdentifier, out var points)
                ? points
                : [];

        return new ContainerListContainerReadModel(
            row.ContainerIdentifier,
            row.ContainerType,
            row.ItemName,
            row.Slug,
            row.ImageFileName,
            row.ImageSourceUrl,
            ToDate(row.ReleasedOnYear, row.ReleasedOnMonth, row.ReleasedOnDay),
            row.Status,
            referencePrice,
            row.ChangePercent7Days,
            row.ChangePercent30Days,
            row.TotalQuantity ?? 0,
            row.ExpectedValue,
            row.OpeningCost,
            row.ReturnRatio,
            ToDate(row.ValuationYear, row.ValuationMonth, row.ValuationDay),
            sparkline);
    }

    private static DateOnly? ToDate(int? year, int? month, int? day) =>
        year is { } y && month is { } m && day is { } d ? new DateOnly(y, m, d) : null;
}
