using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// Reads the item page in at most 7 statements: the identifiers (cached on their own, so the read model can be cached with
/// the tags <c>item:{itemIdentifier}</c> and <c>prices:{gameIdentifier}</c>), the item, the variants with their prices,
/// the collections, the containers, the index memberships and the related items. A game that relates items by name
/// (<see cref="RelatedItemsOptions"/>) takes one more, which counts how common each word of the name is.
/// </summary>
/// <remarks>
/// Related items, up to <see cref="RelatedItemCount"/>, never the item itself and never an item whose page is
/// <c>Hidden</c>: first what belongs to the item by the data of its game, up to 6 of the same kind and up to 6 materials and
/// products (<see cref="ItemRelations"/>), then up to 8 of the same collection, then in the listed games up to 6 that share the rarest words of the
/// name, then up to 6 of the same deepest category (a weapon), then up to 6 nearest in reference price within the item class
/// (search playbook section 6.2, row Item). Inside the groups after the relations the items nearest in reference price come first, items
/// without a price last, then by name.
/// </remarks>
internal sealed class ItemPageQuery(
    VirtualEconomyIndexDbContext context,
    ICachedQuery cachedQuery,
    TimeProvider timeProvider,
    IOptions<FreshnessOptions> freshnessOptions,
    IOptions<RelatedItemsOptions> relatedItemsOptions) : IItemPageQuery
{
    internal const int SameCollectionCount = 8;
    internal const int SimilarNameCount = 6;
    internal const int SameCategoryCount = 6;
    internal const int NearestPriceCount = 6;
    internal const int RelationCount = 6;
    internal const int RelatedItemCount = RelationCount + RelationCount + SameCollectionCount + SimilarNameCount + SameCategoryCount + NearestPriceCount;

    private const int DropProbabilityDecimals = 10;
    private const string CacheKeyPrefix = "ItemPage";
    private const string IdentifiersCacheKeyPrefix = "ItemPageIdentifiers";

    private static readonly string ReferenceCurrencyCode = CurrencyCode.UnitedStatesDollar.Value;

    public async Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(gameSlug);
        ArgumentNullException.ThrowIfNull(itemSlug);

        var identifiers = await cachedQuery.GetOrCreateAsync(
            $"{IdentifiersCacheKeyPrefix}:{gameSlug}:{itemSlug}",
            QueryCachePolicyNames.ItemPage,
            [],
            token => ReadIdentifiersAsync(gameSlug, itemSlug, token),
            cancellationToken);

        if (identifiers is null)
        {
            return null;
        }

        return await cachedQuery.GetOrCreateAsync(
            $"{CacheKeyPrefix}:{gameSlug}:{itemSlug}",
            QueryCachePolicyNames.ItemPage,
            [CacheTags.Item(identifiers.ItemIdentifier), CacheTags.Prices(identifiers.GameIdentifier)],
            token => ReadAsync(identifiers.ItemIdentifier, token),
            cancellationToken);
    }

    private async Task<ItemPageIdentifiers?> ReadIdentifiersAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken)
    {
        return await (
                from item in context.Set<Item>().AsNoTracking()
                join game in context.Set<Game>().AsNoTracking() on item.GameIdentifier equals game.Identifier
                where game.Slug == gameSlug && item.Slug == itemSlug
                select new ItemPageIdentifiers(item.Identifier, item.GameIdentifier))
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<ItemPageReadModel?> ReadAsync(int itemIdentifier, CancellationToken cancellationToken)
    {
        var header = await ReadHeaderAsync(itemIdentifier, cancellationToken);
        if (header is null)
        {
            return null;
        }

        var variants = await ReadVariantsAsync(itemIdentifier, header.NativeCurrencyCode ?? ReferenceCurrencyCode, cancellationToken);
        var collections = await ReadCollectionsAsync(itemIdentifier, cancellationToken);
        var containers = await ReadContainersAsync(itemIdentifier, cancellationToken);
        var indexMemberships = await ReadIndexMembershipsAsync(itemIdentifier, cancellationToken);

        var defaultVariantReferencePrice = variants
            .FirstOrDefault(variant => variant.Identifier == header.DefaultVariantIdentifier)?
            .ReferencePrice?
            .Amount;
        var relatedItems = await ReadRelatedItemsAsync(
            header,
            hasCollection: collections.Count > 0,
            defaultVariantReferencePrice,
            cancellationToken);

        return new ItemPageReadModel(
            new ItemPageGameReadModel(header.GameIdentifier, header.GameSlug, header.GameName, header.GameShortName),
            new ItemPageItemReadModel(
                header.ItemIdentifier,
                header.Name,
                header.Slug,
                header.Description,
                header.ImageSourceUrl,
                header.ImageFileName,
                header.ReleasedOn,
                header.Status,
                header.ClassKey,
                header.TemplateName,
                header.RarityName,
                header.RarityColourHex,
                header.AttributesJson),
            header.IndexState ?? IndexState.Hidden,
            BuildBreadcrumb(header),
            header.DefaultVariantIdentifier,
            variants,
            collections,
            containers,
            indexMemberships,
            relatedItems);
    }

    private async Task<ItemPageHeaderRow?> ReadHeaderAsync(int itemIdentifier, CancellationToken cancellationToken)
    {
        return await context.Set<Item>()
            .AsNoTracking()
            .Where(item => item.Identifier == itemIdentifier)
            .Select(item => new ItemPageHeaderRow
            {
                GameIdentifier = item.Game!.Identifier,
                GameSlug = item.Game.Slug,
                GameName = item.Game.Name,
                GameShortName = item.Game.ShortName,
                NativeCurrencyCode = context.Set<Currency>().Where(currency => currency.Identifier == item.Game.NativeCurrencyIdentifier).Select(currency => currency.Code).FirstOrDefault(),
                ItemIdentifier = item.Identifier,
                SourceKey = item.SourceKey,
                Name = item.Name,
                Slug = item.Slug,
                Description = item.Description,
                ImageSourceUrl = item.ImageSourceUrl,
                ImageFileName = item.ImageFileName,
                ReleasedOnYear = item.ReleasedOn.HasValue ? item.ReleasedOn.Value.Year : null,
                ReleasedOnMonth = item.ReleasedOn.HasValue ? item.ReleasedOn.Value.Month : null,
                ReleasedOnDay = item.ReleasedOn.HasValue ? item.ReleasedOn.Value.Day : null,
                Status = item.Status,
                DefaultVariantIdentifier = item.DefaultVariantIdentifier,
                AttributesJson = item.AttributesJson,
                ItemClassIdentifier = item.ItemClassIdentifier,
                ClassKey = item.ItemClass!.ClassKey,
                TemplateName = item.ItemClass.TemplateName,
                RarityName = item.Rarity!.Name,
                RarityColourHex = item.Rarity.ColourHex,
                CategoryIdentifier = item.CategoryIdentifier,
                CategoryName = item.Category!.Name,
                CategoryPath = item.Category.Path,
                ParentCategoryName = item.Category.ParentCategory!.Name,
                ParentCategoryPath = item.Category.ParentCategory.Path,
                IndexState = context.Set<PageIndexState>()
                    .Where(state => state.PageType == PageType.Item && state.EntityIdentifier == item.Identifier)
                    .Select(state => (IndexState?)state.State)
                    .FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ItemPageVariantReadModel>> ReadVariantsAsync(int itemIdentifier, string referenceCurrencyCode, CancellationToken cancellationToken)
    {
        var rows = await (
                from variant in context.Set<ItemVariant>().AsNoTracking()
                where variant.ItemIdentifier == itemIdentifier
                join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                    on variant.Identifier equals referencePrice.VariantIdentifier into referencePrices
                from referencePrice in referencePrices.DefaultIfEmpty()
                join summary in context.Set<MarketplaceListingSummary>().AsNoTracking()
                    on new { VariantIdentifier = (int?)variant.Identifier, MarketplaceIdentifier = referencePrice!.LowestMarketplaceIdentifier }
                    equals new { VariantIdentifier = (int?)summary.VariantIdentifier, MarketplaceIdentifier = (short?)summary.MarketplaceIdentifier }
                    into summaries
                from summary in summaries.DefaultIfEmpty()
                orderby variant.SortOrder, variant.Identifier
                select new ItemPageVariantRow
                {
                    Identifier = variant.Identifier,
                    Slug = variant.Slug,
                    Label = variant.Label,
                    AttributesJson = variant.AttributesJson,
                    HasReferencePriceRow = referencePrice != null,
                    ReferencePrice = referencePrice!.Price,
                    CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                    IsPriceFromSales = (bool?)referencePrice.IsFromSales,
                    LowestPrice = referencePrice.LowestPrice,
                    LowestMarketplaceName = referencePrice.LowestMarketplace!.Name,
                    LowestMarketplaceSlug = referencePrice.LowestMarketplace.Slug,
                    LowestMarketplaceCurrencyCode = referencePrice.LowestMarketplace.QuoteCurrency!.Code,
                    LowestLastSeenAtUtc = (DateTime?)summary!.LastSeenAtUtc,
                    MarketplaceCount = (int?)referencePrice.MarketplaceCount,
                    SpreadPercent = referencePrice.SpreadPercent,
                    ChangePercent24Hours = referencePrice.ChangePercent24Hours,
                    ChangePercent7Days = referencePrice.ChangePercent7Days,
                    ChangePercent30Days = referencePrice.ChangePercent30Days,
                    LiquidityScore = (int?)referencePrice.LiquidityScore,
                    TotalQuantity = (int?)referencePrice.TotalQuantity,
                    ListedValue = (decimal?)referencePrice.ListedValue,
                    HistoryDays = context.Set<ReferencePriceDaily>().Count(daily => daily.VariantIdentifier == variant.Identifier && daily.ClosePrice != null),
                    HistoryLowPrice = context.Set<ReferencePriceDaily>().Where(daily => daily.VariantIdentifier == variant.Identifier).Min(daily => daily.ClosePrice),
                    HistoryHighPrice = context.Set<ReferencePriceDaily>().Where(daily => daily.VariantIdentifier == variant.Identifier).Max(daily => daily.ClosePrice),
                    IsPageServed = context.Set<PageIndexState>().Any(state =>
                        state.PageType == PageType.Variant && state.EntityIdentifier == variant.Identifier && state.State != IndexState.Hidden),
                })
            .ToListAsync(cancellationToken);

        var expiredBeforeUtc = timeProvider.GetUtcNow().UtcDateTime
            .AddMinutes(-freshnessOptions.Value.ExpiredAfterMinutes);

        return rows.Select(row => ToVariant(row, referenceCurrencyCode, expiredBeforeUtc)).ToList();
    }

    private static ItemPageVariantReadModel ToVariant(ItemPageVariantRow row, string referenceCurrencyCode, DateTime expiredBeforeUtc)
    {
        PriceReadModel? referencePrice = row is { ReferencePrice: { } amount, CalculatedAtUtc: { } calculatedAtUtc }
            ? new PriceReadModel(amount, referenceCurrencyCode, null, null, AsUtc(calculatedAtUtc))
            : null;

        PriceReadModel? lowestPrice = row is
        {
            LowestPrice: { } lowestAmount,
            LowestMarketplaceName: { } marketplaceName,
            LowestMarketplaceSlug: { } marketplaceSlug,
            LowestMarketplaceCurrencyCode: { } currencyCode,
            LowestLastSeenAtUtc: { } lastSeenAtUtc,
        } && AsUtc(lastSeenAtUtc) >= expiredBeforeUtc
            ? new PriceReadModel(lowestAmount, currencyCode, marketplaceName, marketplaceSlug, AsUtc(lastSeenAtUtc))
            : null;

        return new ItemPageVariantReadModel(
            row.Identifier,
            row.Slug,
            row.Label,
            row.AttributesJson,
            referencePrice,
            lowestPrice,
            row.HasReferencePriceRow ? row.MarketplaceCount ?? 0 : 0,
            row.SpreadPercent,
            row.ChangePercent24Hours,
            row.ChangePercent7Days,
            row.ChangePercent30Days,
            row.LiquidityScore,
            row.HasReferencePriceRow ? row.TotalQuantity ?? 0 : 0,
            row.HasReferencePriceRow ? row.ListedValue ?? 0m : 0m)
        {
            IsPriceFromSales = row.IsPriceFromSales ?? false,
            HistoryDays = row.HistoryDays,
            HistoryLowPrice = row.HistoryLowPrice,
            HistoryHighPrice = row.HistoryHighPrice,
            IsPageServed = row.IsPageServed,
        };
    }

    private async Task<IReadOnlyList<ItemPageCollectionReadModel>> ReadCollectionsAsync(int itemIdentifier, CancellationToken cancellationToken)
    {
        return await (
                from collectionItem in context.Set<CollectionItem>().AsNoTracking()
                where collectionItem.ItemIdentifier == itemIdentifier
                join collection in context.Set<Collection>().AsNoTracking()
                    on collectionItem.CollectionIdentifier equals collection.Identifier
                orderby collection.Name, collection.Identifier
                select new ItemPageCollectionReadModel(
                    collection.Name,
                    collection.Slug,
                    context.Set<PageIndexState>().Any(state =>
                        state.PageType == PageType.Collection && state.EntityIdentifier == collection.Identifier && state.State != IndexState.Hidden)))
            .ToListAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ItemPageContainerReadModel>> ReadContainersAsync(int itemIdentifier, CancellationToken cancellationToken)
    {
        var rows = await (
                from content in context.Set<ContainerContent>().AsNoTracking()
                where content.ItemIdentifier == itemIdentifier
                join container in context.Set<Container>().AsNoTracking()
                    on content.ContainerIdentifier equals container.Identifier
                join rarity in context.Set<Rarity>().AsNoTracking()
                    on content.RarityIdentifier equals (short?)rarity.Identifier into rarities
                from rarity in rarities.DefaultIfEmpty()
                join odds in context.Set<ContainerRarityOdds>().AsNoTracking()
                    on new { ContainerIdentifier = content.ContainerIdentifier, RarityIdentifier = content.RarityIdentifier }
                    equals new { ContainerIdentifier = odds.ContainerIdentifier, RarityIdentifier = (short?)odds.RarityIdentifier }
                    into oddsRows
                from odds in oddsRows.DefaultIfEmpty()
                orderby container.Item!.Name, container.Identifier
                select new ItemPageContainerRow
                {
                    Name = container.Item!.Name,
                    Slug = container.Item!.Slug,
                    ImageSourceUrl = container.Item!.ImageSourceUrl,
                    ContainerType = container.ContainerType,
                    IsPageServed = context.Set<PageIndexState>().Any(state =>
                        state.PageType == PageType.Container && state.EntityIdentifier == container.Identifier && state.State != IndexState.Hidden),
                    RarityName = rarity!.Name,
                    IsSpecialItem = content.IsSpecialItem,
                    DropProbability = content.DropProbability,
                    RarityProbability = (decimal?)odds!.Probability,
                    RarityItemCount = context.Set<ContainerContent>().Count(other =>
                        other.ContainerIdentifier == content.ContainerIdentifier
                        && other.RarityIdentifier == content.RarityIdentifier),
                })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new ItemPageContainerReadModel(
                row.Name,
                row.Slug,
                row.ContainerType,
                row.IsPageServed,
                row.RarityName,
                row.IsSpecialItem,
                row.DropProbability ?? (row is { RarityProbability: { } probability, RarityItemCount: > 0 }
                    ? Math.Round(probability / row.RarityItemCount, DropProbabilityDecimals, MidpointRounding.AwayFromZero)
                    : null))
            {
                ImageSourceUrl = row.ImageSourceUrl,
            })
            .ToList();
    }

    private async Task<IReadOnlyList<ItemPageIndexMembershipReadModel>> ReadIndexMembershipsAsync(int itemIdentifier, CancellationToken cancellationToken)
    {
        return await (
                from constituent in context.Set<IndexConstituent>().AsNoTracking()
                join variant in context.Set<ItemVariant>().AsNoTracking()
                    on constituent.VariantIdentifier equals variant.Identifier
                where variant.ItemIdentifier == itemIdentifier && constituent.EffectiveToDate == null
                orderby constituent.IndexIdentifier, variant.SortOrder, variant.Identifier
                select new ItemPageIndexMembershipReadModel(
                    constituent.Index!.Slug,
                    constituent.Index.Name,
                    context.Set<PageIndexState>().Any(state =>
                        state.PageType == PageType.Index && state.EntityIdentifier == constituent.IndexIdentifier && state.State != IndexState.Hidden),
                    constituent.VariantIdentifier,
                    constituent.Weight))
            .ToListAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<ItemPageRelatedItemReadModel>> ReadRelatedItemsAsync(
        ItemPageHeaderRow header,
        bool hasCollection,
        decimal? referencePrice,
        CancellationToken cancellationToken)
    {
        var itemIdentifier = header.ItemIdentifier;
        IQueryable<ItemPageRelatedItemRow>? query = null;

        var relations = ItemRelations.Read(header.GameSlug, header.SourceKey);
        foreach (var relation in relations)
        {
            var sourceKeys = relation.SourceKeys;
            query = Append(query, Candidates(header, relation.Group)
                .Where(candidate => sourceKeys.Contains(candidate.Row.SourceKey))
                .Select(candidate => candidate.Row));
        }

        if (hasCollection)
        {
            query = Append(query, OrderByNearestPrice(
                    Candidates(header, ItemPageRelatedItemGroup.SameCollection).Where(candidate => context.Set<CollectionItem>().Any(collectionItem =>
                        collectionItem.ItemIdentifier == candidate.Row.Identifier
                        && context.Set<CollectionItem>().Any(own =>
                            own.ItemIdentifier == itemIdentifier && own.CollectionIdentifier == collectionItem.CollectionIdentifier))),
                    referencePrice)
                .Take(SameCollectionCount)
                .Select(candidate => candidate.Row));
        }

        relatedItemsOptions.Value.Games.TryGetValue(header.GameSlug, out var gameOptions);
        if (gameOptions is { SimilarNames: true } && !gameOptions.CategoriesWithoutSimilarNames.Contains(header.CategoryPath, StringComparer.Ordinal))
        {
            var name = ItemNameWords.NameOf(header.Name, header.AttributesJson);
            var words = await ReadDistinctiveWordsAsync(header, name, cancellationToken);
            if (words.Count > 0)
            {
                query = Append(query, OrderBySharedWords(Candidates(header, ItemPageRelatedItemGroup.SimilarName), name, words, referencePrice)
                    .Take(SameCollectionCount + SimilarNameCount)
                    .Select(candidate => candidate.Row));
            }
        }

        if (header.CategoryIdentifier is { } categoryIdentifier && gameOptions is not { SameCategory: false })
        {
            query = Append(query, OrderByNearestPrice(
                    Candidates(header, ItemPageRelatedItemGroup.SameCategory).Where(candidate => candidate.CategoryIdentifier == categoryIdentifier),
                    referencePrice)
                .Take(SameCollectionCount + SimilarNameCount + SameCategoryCount)
                .Select(candidate => candidate.Row));
        }

        if (referencePrice is { } price)
        {
            var itemClassIdentifier = header.ItemClassIdentifier;
            query = Append(query, Candidates(header, ItemPageRelatedItemGroup.NearestPrice)
                .Where(candidate => candidate.ItemClassIdentifier == itemClassIdentifier && candidate.Row.ReferencePrice != null)
                .OrderBy(candidate => candidate.Row.ReferencePrice > price
                    ? candidate.Row.ReferencePrice - price
                    : price - candidate.Row.ReferencePrice)
                .ThenBy(candidate => candidate.Row.Identifier)
                .Take(RelatedItemCount)
                .Select(candidate => candidate.Row));
        }

        if (query is null)
        {
            return [];
        }

        var rows = await query.ToListAsync(cancellationToken);
        return SelectRelatedItems([.. InOrderOf(relations, rows), .. rows.Where(row => relations.All(relation => relation.Group != row.Group))], header.NativeCurrencyCode);
    }

    /// <summary>The rows of the relations, in the order the file gives them.</summary>
    private static IEnumerable<ItemPageRelatedItemRow> InOrderOf(IReadOnlyList<ItemRelation> relations, IReadOnlyList<ItemPageRelatedItemRow> rows) =>
        relations.SelectMany(relation => relation.SourceKeys.SelectMany(sourceKey =>
            rows.Where(row => row.Group == relation.Group && string.Equals(row.SourceKey, sourceKey, StringComparison.Ordinal))));

    /// <summary>
    /// Takes the groups in order, each up to its count, skipping items already taken. The relations come first, in the order of the rows.
    /// </summary>
    internal static IReadOnlyList<ItemPageRelatedItemReadModel> SelectRelatedItems(IReadOnlyList<ItemPageRelatedItemRow> rows, string? nativeCurrencyCode = null)
    {
        var selected = new List<ItemPageRelatedItemRow>(RelatedItemCount);
        var takenIdentifiers = new HashSet<int>();

        var relationGroups = rows.Select(row => row.Group)
            .Where(group => group is ItemPageRelatedItemGroup.SameKind or ItemPageRelatedItemGroup.MaterialOrProduct)
            .Distinct()
            .Select(group => (group, RelationCount));
        foreach (var (group, count) in relationGroups.Concat(
                 [
                     (ItemPageRelatedItemGroup.SameCollection, SameCollectionCount),
                     (ItemPageRelatedItemGroup.SimilarName, SimilarNameCount),
                     (ItemPageRelatedItemGroup.SameCategory, SameCategoryCount),
                     (ItemPageRelatedItemGroup.NearestPrice, NearestPriceCount),
                 ]))
        {
            var taken = 0;
            foreach (var row in rows.Where(row => row.Group == group))
            {
                if (taken == count)
                {
                    break;
                }

                if (takenIdentifiers.Add(row.Identifier))
                {
                    selected.Add(row);
                    taken++;
                }
            }
        }

        return selected
            .Select(row => new ItemPageRelatedItemReadModel(
                row.Group,
                row.Identifier,
                row.Name,
                row.Slug,
                row.ImageSourceUrl,
                row.ImageFileName,
                row is { ReferencePrice: { } amount, CalculatedAtUtc: { } calculatedAtUtc }
                    ? new PriceReadModel(amount, nativeCurrencyCode ?? ReferenceCurrencyCode, null, null, AsUtc(calculatedAtUtc))
                    : null,
                row.ChangePercent7Days,
                row.RarityName)
            { AttributesJson = row.AttributesJson })
            .ToList();
    }

    private static IQueryable<ItemPageRelatedItemRow> Append(IQueryable<ItemPageRelatedItemRow>? query, IQueryable<ItemPageRelatedItemRow> next) =>
        query is null ? next : query.Concat(next);

    /// <summary>Items of the same game with a page that is not <c>Hidden</c>, the item itself excluded.</summary>
    private IQueryable<RelatedCandidate> Candidates(ItemPageHeaderRow header, ItemPageRelatedItemGroup relatedGroup)
    {
        var gameIdentifier = header.GameIdentifier;
        var itemIdentifier = header.ItemIdentifier;

        return
            from item in context.Set<Item>().AsNoTracking()
            join referencePrice in context.Set<ReferencePrice>().AsNoTracking()
                on item.DefaultVariantIdentifier equals (int?)referencePrice.VariantIdentifier into referencePrices
            from referencePrice in referencePrices.DefaultIfEmpty()
            where item.GameIdentifier == gameIdentifier
                && item.Identifier != itemIdentifier
                && context.Set<PageIndexState>().Any(state =>
                    state.PageType == PageType.Item
                    && state.EntityIdentifier == item.Identifier
                    && state.State != IndexState.Hidden)
            select new RelatedCandidate
            {
                CategoryIdentifier = item.CategoryIdentifier,
                ItemClassIdentifier = item.ItemClassIdentifier,
                Row = new ItemPageRelatedItemRow
                {
                    Group = relatedGroup,
                    Identifier = item.Identifier,
                    SourceKey = item.SourceKey,
                    Name = item.Name,
                    Slug = item.Slug,
                    ImageSourceUrl = item.ImageSourceUrl,
                    ImageFileName = item.ImageFileName,
                    ReferencePrice = referencePrice!.Price,
                    CalculatedAtUtc = (DateTime?)referencePrice.CalculatedAtUtc,
                    ChangePercent7Days = referencePrice.ChangePercent7Days,
                    RarityName = item.Rarity!.Name,
                    AttributesJson = item.AttributesJson,
                },
            };
    }

    /// <summary>
    /// <c>LIKE</c> patterns for the words of the name that also start in the name of another item, the rarest first. A word that starts
    /// in too many names is left out (<see cref="RelatedItemsOptions.CommonWordPercent"/>),
    /// unless every word is that common: then the items that share most of them come first, as with "Rune platebody".
    /// </summary>
    private async Task<IReadOnlyList<string>> ReadDistinctiveWordsAsync(ItemPageHeaderRow header, string name, CancellationToken cancellationToken)
    {
        var words = ItemNameWords.Read(name);
        if (words.Count == 0)
        {
            return [];
        }

        var gameIdentifier = header.GameIdentifier;
        var patterns = FillPatterns([.. words.Select(word => $"% {word}%")]);
        var (first, second, third, fourth) = (patterns[0], patterns[1], patterns[2], patterns[3]);
        var counts = await context.Set<Item>()
            .AsNoTracking()
            .Where(item => item.GameIdentifier == gameIdentifier)
            .GroupBy(item => item.GameIdentifier)
            .Select(items => new[]
            {
                items.Count(),
                items.Count(item => EF.Functions.Like(" " + item.Name, first)),
                items.Count(item => EF.Functions.Like(" " + item.Name, second)),
                items.Count(item => EF.Functions.Like(" " + item.Name, third)),
                items.Count(item => EF.Functions.Like(" " + item.Name, fourth)),
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (counts is not [var itemCount, .. var wordCounts])
        {
            return [];
        }

        var shared = wordCounts
            .Zip(patterns, (count, pattern) => (Count: count, Pattern: pattern))
            .Where(word => word.Count > 1)
            .OrderBy(word => word.Count)
            .ToList();
        var maximumCount = relatedItemsOptions.Value.MaximumItemsPerWord(itemCount);
        var distinctive = shared.Where(word => word.Count <= maximumCount).ToList();
        return [.. (distinctive.Count > 0 ? distinctive : shared).Select(word => word.Pattern)];
    }

    /// <summary>Fills up to <see cref="ItemNameWords.MaximumCount"/> with a pattern that no name matches.</summary>
    private static string[] FillPatterns(IReadOnlyList<string> patterns) =>
        [.. patterns, .. Enumerable.Repeat(string.Empty, ItemNameWords.MaximumCount - patterns.Count)];

    /// <summary>The items that share a word: those whose name starts with the whole name first, such as another printing of a card, then a rarer word counting more than all commoner ones together, then nearest in price.</summary>
    private static IQueryable<RelatedCandidate> OrderBySharedWords(IQueryable<RelatedCandidate> candidates, string name, IReadOnlyList<string> patternsRarestFirst, decimal? referencePrice)
    {
        var patterns = FillPatterns(patternsRarestFirst);
        var (first, second, third, fourth) = (patterns[0], patterns[1], patterns[2], patterns[3]);
        return candidates
            .Where(candidate => EF.Functions.Like(" " + candidate.Row.Name, first)
                || EF.Functions.Like(" " + candidate.Row.Name, second)
                || EF.Functions.Like(" " + candidate.Row.Name, third)
                || EF.Functions.Like(" " + candidate.Row.Name, fourth))
            .OrderByDescending(candidate => candidate.Row.Name.StartsWith(name))
            .ThenByDescending(candidate =>
                (EF.Functions.Like(" " + candidate.Row.Name, first) ? 8 : 0)
                + (EF.Functions.Like(" " + candidate.Row.Name, second) ? 4 : 0)
                + (EF.Functions.Like(" " + candidate.Row.Name, third) ? 2 : 0)
                + (EF.Functions.Like(" " + candidate.Row.Name, fourth) ? 1 : 0))
            .ThenBy(candidate => candidate.Row.ReferencePrice == null)
            .ThenBy(candidate => candidate.Row.ReferencePrice > referencePrice
                ? candidate.Row.ReferencePrice - referencePrice
                : referencePrice - candidate.Row.ReferencePrice)
            .ThenBy(candidate => candidate.Row.Name)
            .ThenBy(candidate => candidate.Row.Identifier);
    }

    private static IQueryable<RelatedCandidate> OrderByNearestPrice(IQueryable<RelatedCandidate> candidates, decimal? referencePrice) =>
        candidates
            .OrderBy(candidate => candidate.Row.ReferencePrice == null)
            .ThenBy(candidate => candidate.Row.ReferencePrice > referencePrice
                ? candidate.Row.ReferencePrice - referencePrice
                : referencePrice - candidate.Row.ReferencePrice)
            .ThenBy(candidate => candidate.Row.Name)
            .ThenBy(candidate => candidate.Row.Identifier);

    private static List<BreadcrumbEntryReadModel> BuildBreadcrumb(ItemPageHeaderRow header)
    {
        var gamePath = $"/{header.GameSlug}/";
        var breadcrumb = new List<BreadcrumbEntryReadModel> { new(header.GameName, gamePath) };

        if (header is { ParentCategoryName: { } parentName, ParentCategoryPath: { } parentPath })
        {
            breadcrumb.Add(new BreadcrumbEntryReadModel(parentName, $"{gamePath}{parentPath}/"));
        }

        if (header is { CategoryName: { } categoryName, CategoryPath: { } categoryPath })
        {
            breadcrumb.Add(new BreadcrumbEntryReadModel(categoryName, $"{gamePath}{categoryPath}/"));
        }

        breadcrumb.Add(new BreadcrumbEntryReadModel(header.Name, $"{gamePath}items/{header.Slug}/"));
        return breadcrumb;
    }

    private static DateTime AsUtc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private sealed class RelatedCandidate
    {
        public int? CategoryIdentifier { get; init; }

        public short ItemClassIdentifier { get; init; }

        public ItemPageRelatedItemRow Row { get; init; } = new();
    }
}
