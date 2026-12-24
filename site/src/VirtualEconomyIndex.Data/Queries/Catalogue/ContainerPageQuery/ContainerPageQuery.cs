using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads the case page in at most 7 statements: the identifiers (cached on their own, so the read model can be cached with
/// the tags <c>item:{containerItemIdentifier}</c> and <c>prices:{gameIdentifier}</c>), the container with its key, prices,
/// page state and newest valuation, the rarity odds, the contents (by the primary key of <c>container_contents</c>), all
/// variants of all content items with their reference prices, the valuation history and the collections.
/// </summary>
/// <remarks>
/// Tiers are the rarities with odds for the container and the rarities of its contents, ordered by the rarity's
/// <c>sort_order</c>. A content row without a rarity belongs to no tier and is not shown. Items in a tier are ordered by
/// name; variants by their <c>sort_order</c>.
/// </remarks>
internal sealed class ContainerPageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider) : IContainerPageQuery
{
    internal const int ValuationHistoryDays = 90;

    private const int ItemProbabilityDecimals = 10;
    private const string CacheKeyPrefix = "ContainerPage";
    private const string IdentifiersCacheKeyPrefix = "ContainerPageIdentifiers";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<ContainerPageReadModel?> GetAsync(string gameSlug, string containerSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(containerSlug);

        var identifiers = await cachedQuery.GetOrCreateAsync(
            $"{IdentifiersCacheKeyPrefix}:{gameSlug}:{containerSlug}",
            QueryCachePolicyNames.ItemPage,
            [],
            token => ReadIdentifiersAsync(gameSlug, containerSlug, token),
            cancellationToken);

        if (identifiers is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{containerSlug}",
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Item(identifiers.ContainerItemIdentifier), CacheTags.Prices(identifiers.GameIdentifier)],
            token => ReadAsync(identifiers.ContainerIdentifier, token),
            cancellationToken);
    }

    private async Task<ContainerPageIdentifiers?> ReadIdentifiersAsync(string gameSlug, string containerSlug, CancellationToken cancellationToken)
    {
        return await (
                from item in context.Set<Item>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                join container in context.Set<Container>().AsNoTracking() on item.Identifier equals container.ItemIdentifier
                where game.Slug == gameSlug && item.Slug == containerSlug
                select new ContainerPageIdentifiers(container.Identifier, item.Identifier, item.GameIdentifier))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<ContainerPageReadModel?> ReadAsync(int containerIdentifier, CancellationToken cancellationToken)
    {
        var header = await ReadHeaderAsync(containerIdentifier, cancellationToken);
        if (header is null)
        {
            return null;
        }

        var tierRows = await ReadTierRowsAsync(containerIdentifier, cancellationToken);
        var contentRows = await ReadContentRowsAsync(containerIdentifier, cancellationToken);
        var variantRows = await ReadVariantRowsAsync(containerIdentifier, cancellationToken);
        var valuationHistory = await ReadValuationHistoryAsync(containerIdentifier, cancellationToken);
        var collections = await ReadCollectionsAsync(containerIdentifier, cancellationToken);

        return new ContainerPageReadModel(
            new ContainerPageGameReadModel(header.GameIdentifier, header.GameSlug, header.GameName, header.GameShortName),
            new ContainerPageContainerReadModel(
                header.ContainerIdentifier,
                header.ContainerType,
                header.ContainerAttributesJson,
                header.ItemIdentifier,
                header.Name,
                header.Slug,
                header.ImageSourceUrl,
                header.ImageFileName,
                header.ReleasedOn,
                header.Status),
            header.IndexState ?? IndexState.Hidden,
            ToReferencePrice(header.ReferencePrice, header.ReferenceCalculatedAtUtc),
            header is { KeyItemIdentifier: not null, KeyName: { } keyName, KeySlug: { } keySlug }
                ? new ContainerPageKeyReadModel(
                    keyName,
                    keySlug,
                    ToReferencePrice(header.KeyReferencePrice, header.KeyReferenceCalculatedAtUtc))
                : null,
            BuildTiers(tierRows, contentRows, WhatCanDrop(header.ContainerType, variantRows)),
            header is
            {
                ExpectedValue: { } expectedValue,
                OpeningCost: { } openingCost,
                ReturnRatio: { } returnRatio,
                PricedContentShare: { } pricedContentShare,
                ValuationCalculatedAtUtc: { } calculatedAtUtc,
            }
                ? new ContainerPageValuationReadModel(expectedValue, openingCost, returnRatio, pricedContentShare, AsUtc(calculatedAtUtc))
                : null,
            valuationHistory,
            collections)
        {
            DefaultVariant = header is { VariantIdentifier: { } variantIdentifier, VariantSlug: { } variantSlug }
                ? new ContainerPageDefaultVariantReadModel(variantIdentifier, variantSlug, header.ChangePercent24Hours, header.ChangePercent30Days)
                : null,
        };
    }

    private async Task<ContainerPageHeaderRow?> ReadHeaderAsync(int containerIdentifier, CancellationToken cancellationToken)
    {
        var valuations = context.Set<ContainerValuationDaily>().AsNoTracking();

        return await (
                from container in context.Set<Container>().AsNoTracking()
                where container.Identifier == containerIdentifier
                join item in context.Set<Item>().AsNoTracking() on container.ItemIdentifier equals item.Identifier
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
                from referencePrice in referencePrices.DefaultIfEmpty()
                join key in context.Set<Item>().AsNoTracking()
                    on container.KeyItemIdentifier equals (int?)key.Identifier into keys
                from key in keys.DefaultIfEmpty()
                join keyReferencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on key!.DefaultVariantIdentifier equals (int?)keyReferencePrice.VariantIdentifier into keyReferencePrices
                from keyReferencePrice in keyReferencePrices.DefaultIfEmpty()
                select new ContainerPageHeaderRow
                {
                    GameIdentifier = game.Identifier,
                    GameSlug = game.Slug,
                    GameName = game.Name,
                    GameShortName = game.ShortName,
                    ContainerIdentifier = container.Identifier,
                    ContainerType = container.ContainerType,
                    ContainerAttributesJson = container.AttributesJson,
                    ItemIdentifier = item.Identifier,
                    Name = item.Name,
                    Slug = item.Slug,
                    ImageSourceUrl = item.ImageSourceUrl,
                    ImageFileName = item.ImageFileName,
                    ReleasedOnYear = item.ReleasedOn.HasValue ? item.ReleasedOn!.Value.Year : null,
                    ReleasedOnMonth = item.ReleasedOn.HasValue ? item.ReleasedOn!.Value.Month : null,
                    ReleasedOnDay = item.ReleasedOn.HasValue ? item.ReleasedOn!.Value.Day : null,
                    Status = item.Status,
                    VariantIdentifier = item.DefaultVariantIdentifier,
                    VariantSlug = context.Set<ItemVariant>()
                        .Where(variant => variant.Identifier == item.DefaultVariantIdentifier)
                        .Select(variant => variant.Slug)
                        .FirstOrDefault(),
                    ChangePercent24Hours = referencePrice!.ChangePercent24Hours,
                    ChangePercent30Days = referencePrice.ChangePercent30Days,
                    ReferencePrice = referencePrice.Price,
                    ReferenceCalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                    KeyItemIdentifier = container.KeyItemIdentifier,
                    KeyName = key.Name,
                    KeySlug = key.Slug,
                    KeyReferencePrice = keyReferencePrice!.Price,
                    KeyReferenceCalculatedAtUtc = (DateTime?)keyReferencePrice.CalculatedAtUtc,
                    IndexState = context.Set<PageIndexState>()
                        .Where(state => state.PageType == PageType.Container && state.EntityIdentifier == container.Identifier)
                        .Select(state => (IndexState?)state.State)
                        .FirstOrDefault(),
                    ExpectedValue = valuations
                        .Where(valuation => valuation.ContainerIdentifier == container.Identifier)
                        .OrderByDescending(valuation => valuation.ValuationDate)
                        .Select(valuation => (decimal?)valuation.ExpectedValue)
                        .FirstOrDefault(),
                    OpeningCost = valuations
                        .Where(valuation => valuation.ContainerIdentifier == container.Identifier)
                        .OrderByDescending(valuation => valuation.ValuationDate)
                        .Select(valuation => (decimal?)valuation.OpeningCost)
                        .FirstOrDefault(),
                    ReturnRatio = valuations
                        .Where(valuation => valuation.ContainerIdentifier == container.Identifier)
                        .OrderByDescending(valuation => valuation.ValuationDate)
                        .Select(valuation => (decimal?)valuation.ReturnRatio)
                        .FirstOrDefault(),
                    PricedContentShare = valuations
                        .Where(valuation => valuation.ContainerIdentifier == container.Identifier)
                        .OrderByDescending(valuation => valuation.ValuationDate)
                        .Select(valuation => (decimal?)valuation.PricedContentShare)
                        .FirstOrDefault(),
                    ValuationCalculatedAtUtc = valuations
                        .Where(valuation => valuation.ContainerIdentifier == container.Identifier)
                        .OrderByDescending(valuation => valuation.ValuationDate)
                        .Select(valuation => (DateTime?)valuation.CalculatedAtUtc)
                        .FirstOrDefault(),
                })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<List<ContainerPageTierRow>> ReadTierRowsAsync(int containerIdentifier, CancellationToken cancellationToken)
    {
        return await (
                from odds in context.Set<ContainerRarityOdds>().AsNoTracking()
                where odds.ContainerIdentifier == containerIdentifier
                join rarity in context.Set<Rarity>().AsNoTracking() on odds.RarityIdentifier equals rarity.Identifier
                orderby rarity.SortOrder, rarity.Identifier
                select new ContainerPageTierRow
                {
                    RarityIdentifier = rarity.Identifier,
                    RarityKey = rarity.RarityKey,
                    RarityName = rarity.Name,
                    RarityColourHex = rarity.ColourHex,
                    SortOrder = rarity.SortOrder,
                    Probability = odds.Probability,
                })
            .ToListAsync(cancellationToken);
    }

    private async Task<List<ContainerPageContentRow>> ReadContentRowsAsync(int containerIdentifier, CancellationToken cancellationToken)
    {
        return await (
                from content in context.Set<ContainerContent>().AsNoTracking()
                where content.ContainerIdentifier == containerIdentifier
                join item in context.Set<Item>().AsNoTracking() on content.ItemIdentifier equals item.Identifier
                join rarity in context.Set<Rarity>().AsNoTracking()
                    on content.RarityIdentifier equals (short?)rarity.Identifier into rarities
                from rarity in rarities.DefaultIfEmpty()
                orderby item.Name, item.Identifier
                select new ContainerPageContentRow
                {
                    ItemIdentifier = item.Identifier,
                    Name = item.Name,
                    Slug = item.Slug,
                    ImageSourceUrl = item.ImageSourceUrl,
                    ImageFileName = item.ImageFileName,
                    AttributesJson = item.AttributesJson,
                    IsSpecialItem = content.IsSpecialItem,
                    DropProbability = content.DropProbability,
                    RarityIdentifier = content.RarityIdentifier,
                    RarityKey = rarity!.RarityKey,
                    RarityName = rarity.Name,
                    RarityColourHex = rarity.ColourHex,
                    RaritySortOrder = (short?)rarity.SortOrder,
                })
            .ToListAsync(cancellationToken);
    }

    private async Task<List<ContainerPageVariantRow>> ReadVariantRowsAsync(int containerIdentifier, CancellationToken cancellationToken)
    {
        return await (
                from content in context.Set<ContainerContent>().AsNoTracking()
                where content.ContainerIdentifier == containerIdentifier
                join variant in context.Set<ItemVariant>().AsNoTracking() on content.ItemIdentifier equals variant.ItemIdentifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on variant.Identifier equals referencePrice.VariantIdentifier into referencePrices
                from referencePrice in referencePrices.DefaultIfEmpty()
                orderby variant.ItemIdentifier, variant.SortOrder, variant.Identifier
                select new ContainerPageVariantRow
                {
                    ItemIdentifier = variant.ItemIdentifier,
                    Identifier = variant.Identifier,
                    Label = variant.Label,
                    AttributesJson = variant.AttributesJson,
                    ReferencePrice = referencePrice!.Price,
                    CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                })
            .ToListAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ContainerPageValuationPointReadModel>> ReadValuationHistoryAsync(
        int containerIdentifier,
        CancellationToken cancellationToken)
    {
        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var firstDate = today.AddDays(1 - ValuationHistoryDays);

        var rows = await context.Set<ContainerValuationDaily>()
            .AsNoTracking()
            .Where(valuation => valuation.ContainerIdentifier == containerIdentifier
                && valuation.ValuationDate >= firstDate
                && valuation.ValuationDate <= today)
            .OrderBy(valuation => valuation.ValuationDate)
            .Select(valuation => new ContainerPageValuationPointRow
            {
                Year = valuation.ValuationDate.Year,
                Month = valuation.ValuationDate.Month,
                Day = valuation.ValuationDate.Day,
                ExpectedValue = valuation.ExpectedValue,
                OpeningCost = valuation.OpeningCost,
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new ContainerPageValuationPointReadModel(
                new DateOnly(row.Year, row.Month, row.Day),
                row.ExpectedValue,
                row.OpeningCost))
            .ToList();
    }

    private async Task<IReadOnlyList<ContainerPageCollectionReadModel>> ReadCollectionsAsync(
        int containerIdentifier,
        CancellationToken cancellationToken)
    {
        return await context.Set<Collection>()
            .AsNoTracking()
            .Where(collection => context.Set<CollectionItem>().Any(collectionItem =>
                collectionItem.CollectionIdentifier == collection.Identifier
                && context.Set<ContainerContent>().Any(content =>
                    content.ContainerIdentifier == containerIdentifier && content.ItemIdentifier == collectionItem.ItemIdentifier)))
            .OrderBy(collection => collection.Name)
            .ThenBy(collection => collection.Identifier)
            .Select(collection => new ContainerPageCollectionReadModel(collection.Name, collection.Slug))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Only a package can hold a Souvenir. Everywhere else its price says nothing about an opening: one lone offer made a skin
    /// of five cents "up to $1,000".
    /// </summary>
    internal static IReadOnlyList<ContainerPageVariantRow> WhatCanDrop(ContainerType containerType, IReadOnlyList<ContainerPageVariantRow> variantRows) =>
        containerType == ContainerType.Package
            ? variantRows
            : variantRows
                .Where(row => GameAttributeSerializer.Deserialize<CounterStrike2VariantAttributes>(row.AttributesJson) is not { IsSouvenir: true })
                .ToList();

    /// <summary>Groups the contents into tiers: odds rows first, then rarities that have contents but no odds.</summary>
    internal static IReadOnlyList<ContainerPageTierReadModel> BuildTiers(
        IReadOnlyList<ContainerPageTierRow> tierRows,
        IReadOnlyList<ContainerPageContentRow> contentRows,
        IReadOnlyList<ContainerPageVariantRow> variantRows)
    {
        var variantsByItem = variantRows
            .GroupBy(row => row.ItemIdentifier)
            .ToDictionary(group => group.Key, group => group.ToList());

        var tiers = tierRows
            .Select(row => (row.RarityIdentifier, row.SortOrder, row.RarityKey, row.RarityName, row.RarityColourHex, Probability: (decimal?)row.Probability))
            .ToList();

        foreach (var row in contentRows)
        {
            if (row is { RarityIdentifier: { } rarityIdentifier, RarityKey: { } rarityKey, RarityName: { } rarityName, RarityColourHex: { } colourHex, RaritySortOrder: { } sortOrder }
                && tiers.All(tier => tier.RarityIdentifier != rarityIdentifier))
            {
                tiers.Add((rarityIdentifier, sortOrder, rarityKey, rarityName, colourHex, null));
            }
        }

        return tiers
            .OrderBy(tier => tier.SortOrder)
            .ThenBy(tier => tier.RarityIdentifier)
            .Select(tier =>
            {
                var tierContents = contentRows.Where(row => row.RarityIdentifier == tier.RarityIdentifier).ToList();
                var items = tierContents
                    .Select(row => ToItem(
                        row,
                        tier.Probability,
                        tierContents.Count,
                        variantsByItem.TryGetValue(row.ItemIdentifier, out var variants) ? variants : []))
                    .ToList();
                return new ContainerPageTierReadModel(tier.RarityKey, tier.RarityName, tier.RarityColourHex, tier.Probability, items);
            })
            .ToList();
    }

    private static ContainerPageItemReadModel ToItem(
        ContainerPageContentRow row,
        decimal? tierProbability,
        int tierItemCount,
        IReadOnlyList<ContainerPageVariantRow> variants)
    {
        var itemProbability = row.DropProbability ?? (tierProbability is { } probability && tierItemCount > 0
            ? Math.Round(probability / tierItemCount, ItemProbabilityDecimals, MidpointRounding.AwayFromZero)
            : null);

        var priced = variants
            .Where(variant => variant is { ReferencePrice: not null, CalculatedAtUtc: not null })
            .ToList();
        var lowest = priced.OrderBy(variant => variant.ReferencePrice).ThenBy(variant => variant.Identifier).FirstOrDefault();
        var highest = priced.OrderByDescending(variant => variant.ReferencePrice).ThenBy(variant => variant.Identifier).FirstOrDefault();

        return new ContainerPageItemReadModel(
            row.ItemIdentifier,
            row.Name,
            row.Slug,
            row.ImageSourceUrl,
            row.ImageFileName,
            row.IsSpecialItem,
            itemProbability,
            lowest is null ? null : ToReferencePrice(lowest.ReferencePrice, lowest.CalculatedAtUtc),
            highest is null ? null : ToReferencePrice(highest.ReferencePrice, highest.CalculatedAtUtc),
            variants
                .Select(variant => new ContainerPageVariantReadModel(
                    variant.Identifier,
                    variant.Label,
                    variant.AttributesJson,
                    variant.ReferencePrice))
                .ToList(),
            row.AttributesJson);
    }

    private static PriceReadModel? ToReferencePrice(decimal? amount, DateTime? calculatedAtUtc) =>
        amount is { } value && calculatedAtUtc is { } calculated
            ? new PriceReadModel(value, ReferenceCurrencyCode, null, null, AsUtc(calculated))
            : null;

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
