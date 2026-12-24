using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// Inserts the sample rows for indexation, content, search, game updates, the link graph, crawler statistics,
/// distribution and operations (data model section 5), on top of the catalogue part. Cohort 1 is opened with
/// <see cref="CohortPageCount"/> indexable pages. All rows are written in one transaction.
/// </summary>
internal sealed class SiteSampleDataPart : ISampleDataPart
{
    public const int PartOrder = 300;

    public const int CohortPageCount = 20;

    public const string CohortSitemapFileName = "items-cohort-1-1.xml";

    public const int LinkCount = 30;

    public const int InboundLinkCountOfWellLinkedPage = 8;

    public const int InboundLinkCountOfWeakPage = 2;

    public const byte ClickDepthOfPage = 2;

    public const byte ClickDepthOfDeepPage = 5;

    public const string KilowattCaseReleaseSlug = "kilowatt-case-release";

    public const decimal IndexValueBeforeRelease = 1010.00m;

    public const string UnreachableMissingPath = "/cs2/items/unknown-sample-item/";

    /// <summary>Values of <c>LinkGraph:MinimumInboundLinks</c> and the maximum click depth of the search playbook, as the sample report counts them.</summary>
    private const int MinimumInboundLinkCount = 5;

    private const int MaximumClickDepth = 3;

    private const string HiddenReason = "No marketplace has listed the item, so it has no price.";

    private const string SingleMarketplaceReason = "Fewer than two marketplaces list the item.";

    private const short CohortNumber = 1;

    private const int ReleaseAgeInDays = 14;

    private const int UpdateAgeInDays = 10;

    private const int TierContainerAndCollection = 4;

    private const int TierHub = 3;

    private const int TierItem = 2;

    private const int ReleasePriorityFactor = 1_000_000;

    /// <summary>The items among the 27 pages of cohort 1, besides the containers, collections, lists, marketplaces, comparisons and indexes.</summary>
    private static readonly string[] CohortItemNames =
    [
        "AK-47 | Redline",
        "AWP | Asiimov",
        "M4A1-S | Cyrex",
        "AK-47 | Inheritance",
        "AK-47 | Vulcan",
        "★ Karambit | Doppler",
        "AWP | Dragon Lore",
    ];

    private const string ReleasedItemName = "AK-47 | Inheritance";

    public int Order => PartOrder;

    public async Task SeedAsync(SampleDataContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var database = context.Context;
        var now = context.NowUtc;
        var today = DateOnly.FromDateTime(now);

        var game = await database.Set<Game>().AsNoTracking().SingleAsync(candidate => candidate.Slug == SampleCatalogue.GameSlug, cancellationToken);
        var items = await database.Set<Item>().AsNoTracking().OrderBy(item => item.Identifier)
            .Select(item => new SiteSampleItem(item.Identifier, item.Name, item.Slug, item.SourceKey, item.CategoryIdentifier, item.DefaultVariantIdentifier))
            .ToListAsync(cancellationToken);
        var containers = await database.Set<Container>().AsNoTracking().OrderBy(container => container.Identifier).ToListAsync(cancellationToken);
        var collections = await database.Set<Collection>().AsNoTracking().OrderBy(collection => collection.Identifier)
            .Select(collection => new SiteSampleEntity(collection.Identifier, collection.Slug, collection.Name))
            .ToListAsync(cancellationToken);
        var categories = await database.Set<ItemCategory>().AsNoTracking().OrderBy(category => category.Identifier).ToListAsync(cancellationToken);
        var marketplaces = await database.Set<Marketplace>().AsNoTracking().OrderBy(marketplace => marketplace.Identifier).ToListAsync(cancellationToken);
        var indexes = await database.Set<MarketIndex>().AsNoTracking().OrderBy(index => index.Identifier)
            .Select(index => new SiteSampleEntity(index.Identifier, index.Slug, index.Name))
            .ToListAsync(cancellationToken);

        var itemsByIdentifier = items.ToDictionary(item => item.Identifier);
        var pages = PlanPages(game, items, containers, collections, categories, marketplaces, indexes, itemsByIdentifier);
        var contentIdentifiers = SiteSampleContent.Pages
            .Select((page, position) => (page.UrlPath, Identifier: position + 1))
            .ToDictionary(pair => pair.UrlPath, pair => pair.Identifier, StringComparer.Ordinal);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        var cohort = await database.Set<ReleaseCohort>().SingleAsync(candidate => candidate.CohortNumber == CohortNumber, cancellationToken);
        cohort.Status = ReleaseCohortStatus.Open;
        cohort.OpenedAtUtc = now.AddDays(-ReleaseAgeInDays);
        cohort.PageCount = pages.Count(page => page.IsReleasedInCohort);
        cohort.IndexedPageCount = cohort.PageCount * 6 / 10;
        cohort.IndexedShare = 0.6000m;
        cohort.ShareCheckedAtUtc = now.AddDays(-4);

        database.Set<ContentPage>().AddRange(CreateContentPages(game, now, today, indexes, marketplaces, contentIdentifiers));
        database.Set<UrlRedirect>().Add(new UrlRedirect
        {
            CreatedAtUtc = now,
            FromPath = SiteSampleContent.RedirectFromPath,
            ToPath = SiteSampleContent.RedirectToPath,
            StatusCode = 301,
            Reason = SiteSampleContent.RedirectReason,
        });
        await database.SaveChangesAsync(cancellationToken);

        var gameUpdate = await AddGameUpdateAsync(database, game, now, items, containers, collections, contentIdentifiers, cancellationToken);

        var states = CreatePageStates(pages, cohort, gameUpdate, now, contentIdentifiers, game);
        database.Set<PageIndexState>().AddRange(states);
        await database.SaveChangesAsync(cancellationToken);

        database.Set<SearchDocument>().AddRange(CreateSearchDocuments(pages, game, now, contentIdentifiers));
        AddLinkGraph(database, states, today);
        database.Set<CrawlerHitsDaily>().AddRange(SiteSampleOperations.CreateCrawlerHits(today));
        database.Set<IndexationCheck>().Add(CreateIndexationCheck(today, cohort, now));

        var index = indexes.First();
        var releasedItem = items.Single(item => item.Name == ReleasedItemName);
        database.Set<DistributionPost>().AddRange(
            SiteSampleOperations.CreateDistributionPosts(now, index.Slug, index.Identifier, releasedItem.Slug, releasedItem.Identifier));
        database.Set<JobRun>().AddRange(SiteSampleOperations.CreateJobRuns(now));
        database.Set<ConnectorHealth>().AddRange(SiteSampleOperations.CreateConnectorHealth(marketplaces, now));
        await database.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }

    private static IndexationCheck CreateIndexationCheck(DateOnly today, ReleaseCohort cohort, DateTime now)
    {
        var check = SiteSampleOperations.CreateIndexationCheck(today, cohort.Identifier, cohort.PageCount);
        check.CreatedAtUtc = now;
        return check;
    }

    private static List<SitePageEntry> PlanPages(
        Game game,
        List<SiteSampleItem> items,
        List<Container> containers,
        List<SiteSampleEntity> collections,
        List<ItemCategory> categories,
        List<Marketplace> marketplaces,
        List<SiteSampleEntity> indexes,
        Dictionary<int, SiteSampleItem> itemsByIdentifier)
    {
        var pages = new List<SitePageEntry>();
        foreach (var container in containers)
        {
            var item = itemsByIdentifier[container.ItemIdentifier];
            pages.Add(Released(PageType.Container, container.Identifier, game.Identifier, $"/cs2/cases/{item.Slug}/", item.Name, SearchDocumentType.Container, "case container", item.Slug == "kilowatt-case"));
        }

        foreach (var collection in collections)
        {
            pages.Add(Released(PageType.Collection, collection.Identifier, game.Identifier, $"/cs2/collections/{collection.Slug}/", collection.Name, SearchDocumentType.Collection, "collection", collection.Slug == "the-kilowatt-collection"));
        }

        foreach (var category in categories.Where(category => category.Path is "rifles" or "rifles/ak-47" or "stickers"))
        {
            pages.Add(Released(PageType.ItemList, category.Identifier, game.Identifier, $"/cs2/{category.Path}/", category.Name, null, string.Empty, false));
        }

        foreach (var marketplace in marketplaces)
        {
            pages.Add(Released(PageType.Marketplace, marketplace.Identifier, null, $"/marketplaces/{marketplace.Slug}/", marketplace.Name, SearchDocumentType.Marketplace, "marketplace", false));
        }

        foreach (var first in marketplaces)
        {
            foreach (var second in marketplaces.Where(second => string.CompareOrdinal(first.Slug, second.Slug) < 0))
            {
                pages.Add(Released(PageType.MarketplaceComparison, MarketplacePairIdentifier.Combine(first.Identifier, second.Identifier), null, $"/marketplaces/{first.Slug}-vs-{second.Slug}/", $"{first.Name} vs {second.Name}", null, string.Empty, false));
            }
        }

        foreach (var index in indexes)
        {
            pages.Add(Released(PageType.Index, index.Identifier, game.Identifier, $"/indexes/{index.Slug}/", index.Name, SearchDocumentType.Index, "index", false));
        }

        var containerItemIdentifiers = containers.Select(container => container.ItemIdentifier).ToHashSet();
        foreach (var item in items.Where(item => !containerItemIdentifiers.Contains(item.Identifier)))
        {
            var sample = SampleCatalogue.Items.Single(candidate => string.Equals(candidate.SourceKey, item.SourceKey, StringComparison.Ordinal));
            var category = categories.Single(candidate => candidate.Identifier == item.CategoryIdentifier);
            var searchText = $"{item.Name} {sample.WeaponName} {sample.FinishName} {category.Name}".Replace("  ", " ", StringComparison.Ordinal).Trim();
            var path = $"/cs2/items/{item.Slug}/";
            var isReleased = sample.Coverage == SampleMarketplaceCoverage.AllMarketplaces && CohortItemNames.Contains(item.Name);
            var (state, reason) = sample.Coverage switch
            {
                SampleMarketplaceCoverage.None => (IndexState.Hidden, HiddenReason),
                SampleMarketplaceCoverage.SkinportOnly => (IndexState.NoIndex, SingleMarketplaceReason),
                _ => (isReleased ? IndexState.Indexable : IndexState.NoIndex, (string?)null),
            };
            pages.Add(new SitePageEntry(
                PageType.Item, item.Identifier, game.Identifier, path, item.Name, searchText, SearchDocumentType.Item, state, reason, isReleased, false));
        }

        return pages;
    }

    private static SitePageEntry Released(
        PageType pageType,
        int entityIdentifier,
        short? gameIdentifier,
        string path,
        string title,
        SearchDocumentType? documentType,
        string searchWords,
        bool isReleaseDayPage) =>
        new(pageType, entityIdentifier, gameIdentifier, path, title, $"{title} {searchWords}".Trim(), documentType, IndexState.Indexable, null, true, isReleaseDayPage);

    private static List<ContentPage> CreateContentPages(
        Game game,
        DateTime now,
        DateOnly today,
        List<SiteSampleEntity> indexes,
        List<Marketplace> marketplaces,
        Dictionary<string, int> contentIdentifiers) =>
        SiteSampleContent.Pages
            .Select(page => new ContentPage
            {
                Identifier = contentIdentifiers[page.UrlPath],
                CreatedAtUtc = now,
                ContentType = page.ContentType,
                SourcePath = page.SourcePath,
                UrlPath = page.UrlPath,
                Title = page.Title,
                Description = page.Description,
                GameIdentifier = page.IsGameSpecific ? game.Identifier : null,
                RelatedEntityType = page.RelatedEntityType,
                RelatedEntityIdentifier = page.RelatedEntityType switch
                {
                    "Index" => indexes.Single(index => index.Slug == page.RelatedEntitySlug).Identifier,
                    "Marketplace" => marketplaces.Single(marketplace => marketplace.Slug == page.RelatedEntitySlug).Identifier,
                    _ => null,
                },
                PublishedOn = today.AddDays(-page.AgeInDays),
                UpdatedOn = today.AddDays(-page.AgeInDays),
                IsDraft = false,
                ContentHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(page.SourcePath))),
            })
            .ToList();

    private static async Task<GameUpdate> AddGameUpdateAsync(
        VirtualEconomyIndexDbContext database,
        Game game,
        DateTime now,
        List<SiteSampleItem> items,
        List<Container> containers,
        List<SiteSampleEntity> collections,
        Dictionary<string, int> contentIdentifiers,
        CancellationToken cancellationToken)
    {
        var caseItem = items.Single(item => item.Slug == "kilowatt-case");
        var container = containers.Single(candidate => candidate.ItemIdentifier == caseItem.Identifier);
        var collection = collections.Single(candidate => candidate.Slug == "the-kilowatt-collection");
        var releasedItem = items.Single(item => item.Name == ReleasedItemName);
        var published = now.AddDays(-UpdateAgeInDays);

        var firstPrice = releasedItem.DefaultVariantIdentifier is { } variantIdentifier
            ? await database.Set<ReferencePrice>().Where(price => price.VariantIdentifier == variantIdentifier)
                .Select(price => price.Price).SingleOrDefaultAsync(cancellationToken)
            : null;
        firstPrice ??= SampleCatalogue.Items.Single(sample => sample.Name == releasedItem.Name).BasePrice;

        var update = new GameUpdate
        {
            Identifier = 1,
            CreatedAtUtc = now,
            GameIdentifier = game.Identifier,
            UpdateType = GameUpdateType.ContainerRelease,
            SourceName = GameUpdateSourceName.CatalogueImport,
            SourceKey = caseItem.SourceKey,
            Title = "Kilowatt Case release",
            Slug = KilowattCaseReleaseSlug,
            PublishedAtUtc = published,
            DetectedAtUtc = published,
            ContentPageIdentifier = contentIdentifiers[SiteSampleContent.UpdateUrlPath],
            Status = GameUpdateStatus.Published,
            IndexValueBefore = IndexValueBeforeRelease,
            Entities =
            [
                new GameUpdateEntity { EntityType = GameUpdateEntityType.Container, EntityIdentifier = container.Identifier },
                new GameUpdateEntity { EntityType = GameUpdateEntityType.Collection, EntityIdentifier = collection.Identifier },
                new GameUpdateEntity
                {
                    EntityType = GameUpdateEntityType.Item,
                    EntityIdentifier = releasedItem.Identifier,
                    FirstObservedPrice = firstPrice,
                    FirstObservedAtUtc = published.AddHours(3),
                },
            ],
        };
        database.Set<GameUpdate>().Add(update);
        await database.SaveChangesAsync(cancellationToken);
        return update;
    }

    private static List<PageIndexState> CreatePageStates(
        List<SitePageEntry> pages,
        ReleaseCohort cohort,
        GameUpdate gameUpdate,
        DateTime now,
        Dictionary<string, int> contentIdentifiers,
        Game game)
    {
        var states = new List<PageIndexState>();
        var identifier = 0;
        foreach (var page in pages)
        {
            identifier++;
            var isCohortPage = page.IsReleasedInCohort && page.State == IndexState.Indexable;
            states.Add(new PageIndexState
            {
                Identifier = identifier,
                CreatedAtUtc = now,
                PageType = page.PageType,
                GameIdentifier = page.GameIdentifier,
                EntityIdentifier = page.EntityIdentifier,
                UrlPath = page.UrlPath,
                State = page.State,
                PassesDataQuality = page.DataQualityReason is null,
                DataQualityReason = page.DataQualityReason,
                ReleasePriority = GetTier(page.PageType) * ReleasePriorityFactor,
                GameUpdateIdentifier = page.IsReleaseDayPage ? gameUpdate.Identifier : null,
                CohortIdentifier = isCohortPage ? cohort.Identifier : null,
                ReleasedAtUtc = isCohortPage ? cohort.OpenedAtUtc : null,
                SitemapFileName = isCohortPage ? CohortSitemapFileName : null,
                ContentChangedAtUtc = now.AddDays(-1),
            });
        }

        foreach (var content in SiteSampleContent.Pages.Where(page => page.ContentType != ContentType.MarketplaceProfile))
        {
            identifier++;
            var isUpdate = content.ContentType == ContentType.Update;
            states.Add(new PageIndexState
            {
                Identifier = identifier,
                CreatedAtUtc = now,
                PageType = isUpdate ? PageType.Update : PageType.Content,
                GameIdentifier = isUpdate ? game.Identifier : null,
                EntityIdentifier = isUpdate ? gameUpdate.Identifier : contentIdentifiers[content.UrlPath],
                UrlPath = content.UrlPath,
                State = IndexState.Indexable,
                PassesDataQuality = true,
                ReleasePriority = TierHub * ReleasePriorityFactor,
                ContentChangedAtUtc = now.AddDays(-content.AgeInDays),
            });
        }

        AssignLinkMeasures(states);
        return states;
    }

    /// <summary>Every <c>Indexable</c> page gets 8 inbound links and click depth 2, except the second-last cohort page with 2 inbound links and the last cohort page with depth 5.</summary>
    private static void AssignLinkMeasures(List<PageIndexState> states)
    {
        foreach (var state in states.Where(state => state.State == IndexState.Indexable))
        {
            state.InboundLinkCount = InboundLinkCountOfWellLinkedPage;
            state.ClickDepth = ClickDepthOfPage;
        }

        var cohortPages = states.Where(state => state.CohortIdentifier is not null).ToList();
        cohortPages[^2].InboundLinkCount = InboundLinkCountOfWeakPage;
        cohortPages[^1].ClickDepth = ClickDepthOfDeepPage;
    }

    private static int GetTier(PageType pageType) => pageType switch
    {
        PageType.Container or PageType.Collection => TierContainerAndCollection,
        PageType.Item or PageType.Variant => TierItem,
        _ => TierHub,
    };

    private static List<SearchDocument> CreateSearchDocuments(
        List<SitePageEntry> pages,
        Game game,
        DateTime now,
        Dictionary<string, int> contentIdentifiers)
    {
        var documents = pages
            .Where(page => page.DocumentType is not null)
            .Select(page => new SearchDocument
            {
                CreatedAtUtc = now,
                DocumentType = page.DocumentType!.Value,
                EntityIdentifier = page.EntityIdentifier,
                GameIdentifier = page.GameIdentifier,
                Title = page.Title,
                SearchText = page.SearchText.Replace("-", string.Empty, StringComparison.Ordinal),
                UrlPath = page.UrlPath,
                PopularityScore = page.State == IndexState.Indexable ? 100 : 10,
            })
            .ToList();

        documents.AddRange(SiteSampleContent.Pages.Select(content => new SearchDocument
        {
            CreatedAtUtc = now,
            DocumentType = SearchDocumentType.Content,
            EntityIdentifier = contentIdentifiers[content.UrlPath],
            GameIdentifier = content.IsGameSpecific ? game.Identifier : null,
            Title = content.Title,
            SearchText = content.Description,
            UrlPath = content.UrlPath,
            PopularityScore = 50,
        }));
        return documents;
    }

    /// <summary>
    /// The 30 internal links: 27 between <c>Indexable</c> pages and one each to a <c>Hidden</c>, a <c>Redirect</c> and a
    /// <c>NotFound</c> target. The report row is written as the task states, with <c>passes_check</c> true although
    /// its counts are not all zero (the data model defines passing as every count zero).
    /// </summary>
    private static void AddLinkGraph(
        VirtualEconomyIndexDbContext database,
        List<PageIndexState> states,
        DateOnly today)
    {
        var indexable = states.Where(state => state.State == IndexState.Indexable).ToList();
        var hidden = states.First(state => state.State == IndexState.Hidden);
        var availableCount = LinkCount - 3;
        var links = new List<InternalLink>(LinkCount);
        for (var offset = 1; links.Count < availableCount; offset++)
        {
            for (var position = 0; position < indexable.Count && links.Count < availableCount; position++)
            {
                var target = indexable[(position + offset) % indexable.Count];
                links.Add(new InternalLink
                {
                    SourcePageIdentifier = indexable[position].Identifier,
                    TargetUrlPath = target.UrlPath,
                    TargetPageIdentifier = target.Identifier,
                    TargetStatus = InternalLinkTargetStatus.Available,
                    LinkCount = 1,
                });
            }
        }

        var source = indexable[0].Identifier;
        links.Add(new InternalLink { SourcePageIdentifier = source, TargetUrlPath = hidden.UrlPath, TargetPageIdentifier = hidden.Identifier, TargetStatus = InternalLinkTargetStatus.Hidden, LinkCount = 1 });
        links.Add(new InternalLink { SourcePageIdentifier = source, TargetUrlPath = SiteSampleContent.RedirectFromPath, TargetStatus = InternalLinkTargetStatus.Redirect, LinkCount = 1 });
        links.Add(new InternalLink { SourcePageIdentifier = source, TargetUrlPath = UnreachableMissingPath, TargetStatus = InternalLinkTargetStatus.NotFound, LinkCount = 1 });
        database.Set<InternalLink>().AddRange(links);

        var reportDate = today.AddDays(-1);
        database.Set<LinkGraphReport>().Add(new LinkGraphReport
        {
            ReportDate = reportDate,
            CrawledPageCount = states.Count(state => state.State != IndexState.Hidden),
            IndexablePageCount = indexable.Count,
            PagesBelowMinimumInboundLinksCount = indexable.Count(state => state.InboundLinkCount < MinimumInboundLinkCount),
            PagesBeyondMaximumClickDepthCount = indexable.Count(state => state.ClickDepth > MaximumClickDepth),
            LinksToHiddenPagesCount = 1,
            LinksToRedirectsCount = 1,
            LinksToMissingPagesCount = 1,
            UnlinkedSitemapUrlCount = 0,
            PassesCheck = true,
            CalculatedAtUtc = reportDate.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc),
        });

        foreach (var state in indexable)
        {
            state.LinksCheckedAtUtc = reportDate.ToDateTime(new TimeOnly(3, 0), DateTimeKind.Utc);
        }
    }
}
