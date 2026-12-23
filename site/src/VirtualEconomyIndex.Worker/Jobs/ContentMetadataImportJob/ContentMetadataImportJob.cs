using System.Globalization;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Jobs.ContentMetadataImportJob;

/// <summary>
/// Mirrors the front matter of every Markdown file under the content folder into <c>content_pages</c> and gives each page its
/// <c>page_index_states</c> row (architecture section 4.2, product specification sections 2.7 and 9.1). The body of a file is
/// never read into the database. A file whose hash equals the stored one is skipped; the whole run is one transaction, so a
/// failed run leaves nothing half written and the next run repeats it.
/// </summary>
public partial class ContentMetadataImportJob(
    VirtualEconomyIndexDbContext database,
    ICacheInvalidationEventWriter cacheInvalidationEventWriter,
    IOptions<ContentMetadataImportJobOptions> options,
    TimeProvider timeProvider,
    ILogger<ContentMetadataImportJob> logger) : IBackgroundJob
{
    /// <summary>Source paths are stored as in the repository: <c>content/&lt;folder&gt;/&lt;file&gt;.md</c>.</summary>
    private const string MethodologyPathPrefix = "/methodology/";
    private const string IndexEntityType = nameof(PageType.Index);
    private const string ArticleFolder = "articles/";
    internal const string SourcePathPrefix = "content/";

    public virtual string Name => nameof(ContentMetadataImportJob);

    public async Task<JobStepResult> RunStepAsync(JobStepContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var directory = Path.GetFullPath(options.Value.Directory, AppContext.BaseDirectory);
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"The content folder '{directory}' does not exist; the publish workflow copies the repository's content folder there.");
        }

        var relativePaths = ListPublishableFiles(directory);
        relativePaths.RemoveAll(path => path.StartsWith(ArticleFolder, StringComparison.Ordinal)
            && options.Value.MovedArticleSlugs.Contains(Path.GetFileNameWithoutExtension(path)));
        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(nowUtc);

        var gameIdentifiers = await database.Set<Game>().AsNoTracking()
            .ToDictionaryAsync(game => game.Slug, game => game.Identifier, StringComparer.Ordinal, cancellationToken);
        var storedRows = await database.Set<ContentPage>().AsNoTracking()
            .Select(page => new StoredPage(page.Identifier, page.SourcePath, page.UrlPath, page.ContentHash))
            .ToListAsync(cancellationToken);
        var storedBySourcePath = storedRows.ToDictionary(row => row.SourcePath, StringComparer.Ordinal);
        var sourcePathOfUrlPath = storedRows.ToDictionary(row => row.UrlPath, row => row.SourcePath, StringComparer.Ordinal);

        var counts = new ImportCounts();
        var writtenPages = new List<WrittenPage>();
        var newPages = new List<(ContentPage Entity, ContentFileMapping Mapping)>();

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);

        foreach (var relativePath in relativePaths)
        {
            cancellationToken.ThrowIfCancellationRequested();
            counts.Read++;
            var sourcePath = SourcePathPrefix + relativePath;
            var bytes = await File.ReadAllBytesAsync(Path.Combine(directory, relativePath), cancellationToken);
            var contentHash = Convert.ToHexStringLower(SHA256.HashData(bytes));
            storedBySourcePath.TryGetValue(sourcePath, out var stored);

            if (stored is not null && string.Equals(stored.ContentHash, contentHash, StringComparison.Ordinal))
            {
                counts.Unchanged++;
                continue;
            }

            var frontMatter = ContentFrontMatterReader.Read(bytes, out var problem);
            var mapping = frontMatter is null
                ? ContentFileMapping.Invalid(problem ?? "The front matter could not be read.")
                : ContentFileMapper.Map(relativePath, frontMatter, today);

            if (mapping.Outcome == ContentFileMappingOutcome.Skipped)
            {
                counts.Skipped++;
                continue;
            }

            short? gameIdentifier = null;
            if (mapping.Outcome == ContentFileMappingOutcome.Mapped && mapping.GameSlug is not null)
            {
                if (gameIdentifiers.TryGetValue(mapping.GameSlug, out var knownGameIdentifier))
                {
                    gameIdentifier = knownGameIdentifier;
                }
                else
                {
                    mapping = ContentFileMapping.Invalid($"The game '{mapping.GameSlug}' is not in the database.");
                }
            }

            if (mapping.Outcome == ContentFileMappingOutcome.Mapped
                && sourcePathOfUrlPath.TryGetValue(mapping.UrlPath!, out var owner)
                && !string.Equals(owner, sourcePath, StringComparison.Ordinal))
            {
                mapping = ContentFileMapping.Invalid($"The address {mapping.UrlPath} is already used by '{owner}'.");
            }

            if (mapping.Outcome == ContentFileMappingOutcome.Invalid)
            {
                counts.Invalid++;
                LogInvalid(sourcePath, mapping.Problem ?? string.Empty);
                continue;
            }

            if (stored is null)
            {
                var entity = new ContentPage { CreatedAtUtc = nowUtc, SourcePath = sourcePath, ContentHash = contentHash };
                Apply(entity, mapping, gameIdentifier);
                database.Set<ContentPage>().Add(entity);
                newPages.Add((entity, mapping));
            }
            else
            {
                await UpdateStoredPageAsync(stored.Identifier, mapping, gameIdentifier, contentHash, cancellationToken);
                writtenPages.Add(new WrittenPage(stored.Identifier, mapping, gameIdentifier));
                if (!string.Equals(stored.UrlPath, mapping.UrlPath, StringComparison.Ordinal))
                {
                    sourcePathOfUrlPath.Remove(stored.UrlPath);
                }
            }

            sourcePathOfUrlPath[mapping.UrlPath!] = sourcePath;
            counts.Changed++;
        }

        await database.SaveChangesAsync(cancellationToken);
        writtenPages.AddRange(newPages.Select(page => new WrittenPage(page.Entity.Identifier, page.Mapping, page.Entity.GameIdentifier)));
        database.ChangeTracker.Clear();

        var seenSourcePaths = relativePaths.Select(path => SourcePathPrefix + path).ToHashSet(StringComparer.Ordinal);
        foreach (var vanished in storedRows.Where(row => !seenSourcePaths.Contains(row.SourcePath)))
        {
            counts.Vanished++;
            if (await WithdrawAsync(vanished.Identifier, nowUtc, cancellationToken) > 0)
            {
                counts.Changed++;
                LogVanished(vanished.SourcePath);
            }
        }

        await WritePageIndexStatesAsync(writtenPages, nowUtc, cancellationToken);
        await HideFormerAddressesAsync(nowUtc, cancellationToken);
        counts.Linked = await LinkUpdatePagesAsync(cancellationToken) + await LinkIndexMethodologyPagesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        if (counts.Changed > 0 || counts.Linked > 0)
        {
            await cacheInvalidationEventWriter.WriteAsync([CacheTags.Content], purgesEdge: true, cancellationToken);
        }

        LogImported(Name, counts.Read, counts.Changed, counts.Unchanged, counts.Invalid, counts.Skipped, counts.Vanished, counts.Linked);
        return JobStepResult.Completed(
            counts.Changed + counts.Linked,
            counts.Invalid,
            string.Create(
                CultureInfo.InvariantCulture,
                $"{counts.Read} files read: {counts.Changed} changed, {counts.Unchanged} unchanged, {counts.Invalid} invalid, {counts.Skipped} skipped, {counts.Vanished} vanished; {counts.Linked} pages linked."));
    }

    /// <summary>
    /// The Markdown files of the folder as paths below it with forward slashes, in ordinal order. Working material is never
    /// imported (<c>content/README.md</c> section 1): a file or folder whose name starts with an underscore, and any
    /// <c>README.md</c>.
    /// </summary>
    internal static List<string> ListPublishableFiles(string directory)
    {
        return Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(directory, path).Replace('\\', '/'))
            .Where(relativePath => relativePath.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
            .Where(relativePath => !relativePath.Split('/').Any(segment => segment.StartsWith('_')))
            .Where(relativePath => !string.Equals(Path.GetFileName(relativePath), "README.md", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    private static void Apply(ContentPage page, ContentFileMapping mapping, short? gameIdentifier)
    {
        page.ContentType = mapping.ContentType!.Value;
        page.UrlPath = mapping.UrlPath!;
        page.Title = mapping.Title!;
        page.Description = mapping.Description!;
        page.AuthorSlug = mapping.AuthorSlug;
        page.GameIdentifier = gameIdentifier;
        page.RelatedEntityType = mapping.RelatedEntityType;
        page.PublishedOn = mapping.PublishedOn;
        page.UpdatedOn = mapping.UpdatedOn;
        page.IsDraft = mapping.IsDraft;
    }

    /// <summary>
    /// A page without its file is no longer listed, linked or in a sitemap. Its row stays as a draft without a hash, so the page
    /// comes back when the file does. Returns 1 when the page was still published.
    /// </summary>
    private async Task<int> WithdrawAsync(int identifier, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var withdrawn = await database.Set<ContentPage>()
            .Where(page => page.Identifier == identifier && !page.IsDraft)
            .ExecuteUpdateAsync(setters => setters.SetProperty(page => page.IsDraft, true).SetProperty(page => page.ContentHash, string.Empty), cancellationToken);
        if (withdrawn > 0)
        {
            await database.Set<PageIndexState>()
                .Where(state => (state.PageType == PageType.Content || state.PageType == PageType.Statistics) && state.EntityIdentifier == identifier)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(state => state.State, IndexState.Hidden)
                        .SetProperty(state => state.ContentChangedAtUtc, nowUtc),
                    cancellationToken);
        }

        return withdrawn;
    }

    private async Task UpdateStoredPageAsync(int identifier, ContentFileMapping mapping, short? gameIdentifier, string contentHash, CancellationToken cancellationToken)
    {
        var contentType = mapping.ContentType!.Value;
        var urlPath = mapping.UrlPath!;
        var title = mapping.Title!;
        var description = mapping.Description!;
        var authorSlug = mapping.AuthorSlug;
        var relatedEntityType = mapping.RelatedEntityType;
        var publishedOn = mapping.PublishedOn;
        var updatedOn = mapping.UpdatedOn;
        var isDraft = mapping.IsDraft;

        await database.Set<ContentPage>()
            .Where(page => page.Identifier == identifier)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(page => page.ContentType, contentType)
                    .SetProperty(page => page.UrlPath, urlPath)
                    .SetProperty(page => page.Title, title)
                    .SetProperty(page => page.Description, description)
                    .SetProperty(page => page.AuthorSlug, authorSlug)
                    .SetProperty(page => page.GameIdentifier, gameIdentifier)
                    .SetProperty(page => page.RelatedEntityType, relatedEntityType)
                    .SetProperty(page => page.PublishedOn, publishedOn)
                    .SetProperty(page => page.UpdatedOn, updatedOn)
                    .SetProperty(page => page.IsDraft, isDraft)
                    .SetProperty(page => page.ContentHash, contentHash),
                cancellationToken);
    }

    /// <summary>
    /// Step 5: every written page except a marketplace profile gets its <c>page_index_states</c> row, <c>Indexable</c> (<c>Hidden</c>
    /// for a draft), with no cohort and a passed data-quality check. The change time is the moment of the import.
    /// </summary>
    private async Task WritePageIndexStatesAsync(List<WrittenPage> pages, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var statePages = pages.Where(page => page.Mapping.ContentType != ContentType.MarketplaceProfile).ToList();
        if (statePages.Count == 0)
        {
            return;
        }

        var urlPaths = statePages.Select(page => page.Mapping.UrlPath!).ToList();
        var existingStates = await database.Set<PageIndexState>().AsNoTracking()
            .Where(state => urlPaths.Contains(state.UrlPath))
            .Select(state => new { state.Identifier, state.UrlPath })
            .ToDictionaryAsync(state => state.UrlPath, state => state.Identifier, StringComparer.Ordinal, cancellationToken);

        foreach (var page in statePages)
        {
            var pageType = page.Mapping.ContentType switch
            {
                ContentType.Update => PageType.Update,
                ContentType.Statistics => PageType.Statistics,
                _ => PageType.Content,
            };
            var indexState = page.Mapping.IsDraft ? IndexState.Hidden : IndexState.Indexable;
            var isUpdate = pageType == PageType.Update;
            var gameIdentifier = page.GameIdentifier;

            if (existingStates.TryGetValue(page.Mapping.UrlPath!, out var stateIdentifier))
            {
                // The entity of an update page is its game update; the link step below keeps that value.
                int? entityIdentifier = page.PageIdentifier;
                var updateQuery = database.Set<PageIndexState>().Where(state => state.Identifier == stateIdentifier);
                if (isUpdate)
                {
                    await updateQuery.ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(state => state.PageType, pageType)
                            .SetProperty(state => state.GameIdentifier, gameIdentifier)
                            .SetProperty(state => state.State, indexState)
                            .SetProperty(state => state.PassesDataQuality, true)
                            .SetProperty(state => state.DataQualityReason, (string?)null)
                            .SetProperty(state => state.CohortIdentifier, (short?)null)
                            .SetProperty(state => state.ContentChangedAtUtc, nowUtc),
                        cancellationToken);
                }
                else
                {
                    await updateQuery.ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(state => state.PageType, pageType)
                            .SetProperty(state => state.GameIdentifier, gameIdentifier)
                            .SetProperty(state => state.EntityIdentifier, entityIdentifier)
                            .SetProperty(state => state.State, indexState)
                            .SetProperty(state => state.PassesDataQuality, true)
                            .SetProperty(state => state.DataQualityReason, (string?)null)
                            .SetProperty(state => state.CohortIdentifier, (short?)null)
                            .SetProperty(state => state.ContentChangedAtUtc, nowUtc),
                        cancellationToken);
                }
            }
            else
            {
                database.Set<PageIndexState>().Add(new PageIndexState
                {
                    CreatedAtUtc = nowUtc,
                    PageType = pageType,
                    GameIdentifier = gameIdentifier,
                    EntityIdentifier = isUpdate ? null : page.PageIdentifier,
                    UrlPath = page.Mapping.UrlPath!,
                    State = indexState,
                    PassesDataQuality = true,
                    ContentChangedAtUtc = nowUtc,
                });
            }
        }

        await database.SaveChangesAsync(cancellationToken);
        database.ChangeTracker.Clear();
    }

    /// <summary>A page that moved to another address answers 404 at the old one, which must leave the sitemap.</summary>
    private Task<int> HideFormerAddressesAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
        database.Set<PageIndexState>()
            .Where(state => (state.PageType == PageType.Content || state.PageType == PageType.Statistics) && state.State != IndexState.Hidden
                && database.Set<ContentPage>().Any(page => page.Identifier == state.EntityIdentifier && page.UrlPath != state.UrlPath))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(state => state.State, IndexState.Hidden)
                    .SetProperty(state => state.ContentChangedAtUtc, nowUtc),
                cancellationToken);

    /// <summary>
    /// The method page of an index is the one with the slug of the index. An index page without it stays out of the search engines
    /// (product specification section 3.14). It looks at every index, so one that is created after its page was imported is linked
    /// too. Returns the number of pages changed.
    /// </summary>
    private async Task<int> LinkIndexMethodologyPagesAsync(CancellationToken cancellationToken)
    {
        var indexes = await database.Set<MarketIndex>().AsNoTracking()
            .Select(index => new { index.Identifier, index.Slug })
            .ToListAsync(cancellationToken);
        var linkedCount = 0;
        foreach (var index in indexes)
        {
            var urlPath = MethodologyPathPrefix + index.Slug + "/";
            int indexIdentifier = index.Identifier;
            linkedCount += await database.Set<ContentPage>()
                .Where(page => page.ContentType == ContentType.Methodology && page.UrlPath == urlPath
                    && (page.RelatedEntityType != IndexEntityType || page.RelatedEntityType == null || page.RelatedEntityIdentifier != indexIdentifier || page.RelatedEntityIdentifier == null))
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(page => page.RelatedEntityType, IndexEntityType)
                        .SetProperty(page => page.RelatedEntityIdentifier, indexIdentifier),
                    cancellationToken);
        }

        return linkedCount;
    }

    /// <summary>
    /// Step 5, the update link: for every published update page whose slug equals a <c>game_updates.slug</c> of the same game, the
    /// game update gets <c>content_page_identifier</c> and the status <c>Published</c>, and the page's state row points at the
    /// game update. It looks at every update page, so a game update detected after its page was imported is linked too; a page
    /// that is linked already changes nothing. Returns the number of game updates changed.
    /// </summary>
    private async Task<int> LinkUpdatePagesAsync(CancellationToken cancellationToken)
    {
        var updatePages = await database.Set<ContentPage>().AsNoTracking()
            .Where(page => page.ContentType == ContentType.Update && !page.IsDraft && page.GameIdentifier != null)
            .Select(page => new { page.Identifier, page.UrlPath, page.GameIdentifier })
            .ToListAsync(cancellationToken);
        if (updatePages.Count == 0)
        {
            return 0;
        }

        var slugOfPage = updatePages.ToDictionary(page => page.Identifier, page => SlugOf(page.UrlPath));
        var slugs = slugOfPage.Values.Distinct(StringComparer.Ordinal).ToList();
        var gameUpdates = await database.Set<GameUpdate>().AsNoTracking()
            .Where(update => slugs.Contains(update.Slug))
            .Select(update => new { update.Identifier, update.GameIdentifier, update.Slug, update.ContentPageIdentifier, update.Status })
            .ToListAsync(cancellationToken);
        var stateIdentifiers = await database.Set<PageIndexState>().AsNoTracking()
            .Where(state => state.PageType == PageType.Update)
            .Select(state => new { state.Identifier, state.UrlPath, state.EntityIdentifier })
            .ToDictionaryAsync(state => state.UrlPath, StringComparer.Ordinal, cancellationToken);

        var linkedCount = 0;
        foreach (var page in updatePages)
        {
            var gameUpdate = gameUpdates.SingleOrDefault(update => update.GameIdentifier == page.GameIdentifier && string.Equals(update.Slug, slugOfPage[page.Identifier], StringComparison.Ordinal));
            if (gameUpdate is null)
            {
                continue;
            }

            var pageIdentifier = page.Identifier;
            var gameUpdateIdentifier = gameUpdate.Identifier;
            if (gameUpdate.ContentPageIdentifier != pageIdentifier || gameUpdate.Status != GameUpdateStatus.Published)
            {
                await database.Set<GameUpdate>()
                    .Where(update => update.Identifier == gameUpdateIdentifier)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(update => update.ContentPageIdentifier, (int?)pageIdentifier)
                            .SetProperty(update => update.Status, GameUpdateStatus.Published),
                        cancellationToken);
                linkedCount++;
            }

            if (stateIdentifiers.TryGetValue(page.UrlPath, out var state) && state.EntityIdentifier != gameUpdateIdentifier)
            {
                var stateIdentifier = state.Identifier;
                await database.Set<PageIndexState>()
                    .Where(row => row.Identifier == stateIdentifier)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(row => row.EntityIdentifier, (int?)gameUpdateIdentifier), cancellationToken);
            }
        }

        return linkedCount;
    }

    /// <summary>The last segment of <c>/{game}/updates/{slug}/</c>.</summary>
    private static string SlugOf(string urlPath) => urlPath.TrimEnd('/')[(urlPath.TrimEnd('/').LastIndexOf('/') + 1)..];

    [LoggerMessage(Level = LogLevel.Warning, Message = "Content file {SourcePath} is invalid and its previous row, if any, is kept: {Problem}")]
    private partial void LogInvalid(string sourcePath, string problem);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Content file {SourcePath} no longer exists or has moved; its page is withdrawn.")]
    private partial void LogVanished(string sourcePath);

    [LoggerMessage(Level = LogLevel.Information, Message = "{JobName}: {FilesRead} files read, {ChangedCount} changed, {UnchangedCount} unchanged, {InvalidCount} invalid, {SkippedCount} skipped, {VanishedCount} vanished, {LinkedCount} pages linked.")]
    private partial void LogImported(string jobName, int filesRead, int changedCount, int unchangedCount, int invalidCount, int skippedCount, int vanishedCount, int linkedCount);

    private sealed record StoredPage(int Identifier, string SourcePath, string UrlPath, string ContentHash);

    private sealed record WrittenPage(int PageIdentifier, ContentFileMapping Mapping, short? GameIdentifier);

    private sealed class ImportCounts
    {
        public int Read { get; set; }

        public int Changed { get; set; }

        public int Unchanged { get; set; }

        public int Invalid { get; set; }

        public int Skipped { get; set; }

        public int Vanished { get; set; }

        public int Linked { get; set; }
    }
}
