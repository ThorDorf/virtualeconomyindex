using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Content;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Features.Content.Documents;

/// <summary>
/// Reads the stored metadata of a page through <see cref="IContentPageQuery"/>, then its Markdown file from the content
/// folder, parses it and builds its body. The document is cached in <see cref="HybridCache"/> under its source path and
/// content hash with the tag <c>content</c>, for the duration of the <c>Editorial</c> output cache policy; a changed file
/// has a new hash and so a new key.
/// </summary>
public sealed partial class ContentDocumentService : IContentDocumentService
{
    /// <summary>Stored source paths are relative to the repository root and start with the content folder (ContentMetadataImportJob).</summary>
    private const string SourcePathPrefix = "content/";

    private const string CacheKeyPrefix = "ContentDocument:";

    private readonly IContentPageQuery contentPageQuery;
    private readonly IContentListQuery contentListQuery;
    private readonly IContentFileParser contentFileParser;
    private readonly IContentBodyBuilder contentBodyBuilder;
    private readonly HybridCache hybridCache;
    private readonly ContentOptions options;
    private readonly int cacheDurationSeconds;
    private readonly string rootDirectory;
    private readonly ILogger<ContentDocumentService> logger;

    public ContentDocumentService(
        IContentPageQuery contentPageQuery,
        IContentListQuery contentListQuery,
        IContentFileParser contentFileParser,
        IContentBodyBuilder contentBodyBuilder,
        HybridCache hybridCache,
        IOptions<ContentOptions> options,
        IOptions<CachingOptions> cachingOptions,
        IHostEnvironment environment,
        ILogger<ContentDocumentService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(cachingOptions);

        this.contentPageQuery = contentPageQuery;
        this.contentListQuery = contentListQuery;
        this.contentFileParser = contentFileParser;
        this.contentBodyBuilder = contentBodyBuilder;
        this.hybridCache = hybridCache;
        this.options = options.Value;
        this.logger = logger;
        rootDirectory = ContentRootDirectoryLocator.Locate(this.options, environment);
        cacheDurationSeconds = cachingOptions.Value.Policies.TryGetValue(OutputCachePolicyNames.Editorial, out var policy) && policy is not null
            ? policy.DurationSeconds
            : 0;
    }

    public async Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(urlPath);

        var page = await contentPageQuery.GetAsync(urlPath, cancellationToken);
        if (page is null)
        {
            return null;
        }

        var filePath = ResolveFilePath(page.SourcePath);
        if (filePath is null)
        {
            LogSourcePathOutsideRoot(page.SourcePath, urlPath);
            return null;
        }

        ContentDocument document;
        try
        {
            document = cacheDurationSeconds > 0
                ? await hybridCache.GetOrCreateAsync(
                    CacheKeyPrefix + page.SourcePath + ":" + page.ContentHash,
                    (Service: this, Page: page, FilePath: filePath),
                    static (state, token) => new ValueTask<ContentDocument>(state.Service.ReadAsync(state.Page, state.FilePath, token)),
                    new HybridCacheEntryOptions
                    {
                        Expiration = TimeSpan.FromSeconds(cacheDurationSeconds),
                        LocalCacheExpiration = TimeSpan.FromSeconds(cacheDurationSeconds),
                        Flags = HybridCacheEntryFlags.DisableDistributedCache,
                    },
                    [CacheTags.Content],
                    cancellationToken)
                : await ReadAsync(page, filePath, cancellationToken);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException or ContentFormatException)
        {
            LogUnreadableFile(page.SourcePath, urlPath, exception.Message);
            return null;
        }

        if (document.FrontMatter.Status == ContentStatus.Draft && !options.ShowDrafts)
        {
            return null;
        }

        return document;
    }

    public async Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken)
    {
        // The list query already leaves out every row stored as a draft, so nothing else is dropped here.
        var list = await contentListQuery.GetAsync(contentType, new PagedRequest(pageNumber, options.ListPageSize), cancellationToken);
        return list.Pages
            .Select(entry => new ContentSummary(
                entry.Title,
                entry.Description,
                entry.UrlPath,
                entry.AuthorSlug,
                entry.GameSlug,
                entry.PublishedOn,
                entry.UpdatedOn))
            .ToList();
    }

    /// <summary>
    /// Maps a stored source path such as <c>content/articles/a.md</c> to a full path inside the content folder, or returns
    /// <c>null</c> when it is rooted, names a parent folder or would leave the folder.
    /// </summary>
    private string? ResolveFilePath(string sourcePath)
    {
        var normalised = sourcePath.Replace('\\', '/');
        if (normalised.StartsWith(SourcePathPrefix, StringComparison.Ordinal))
        {
            normalised = normalised[SourcePathPrefix.Length..];
        }

        if (normalised.Length == 0
            || Path.IsPathRooted(normalised)
            || normalised.StartsWith('/')
            || normalised.Split('/').Any(segment => segment is ".." or "." or ""))
        {
            return null;
        }

        var root = Path.TrimEndingDirectorySeparator(rootDirectory) + Path.DirectorySeparatorChar;
        var fullPath = Path.GetFullPath(Path.Combine(root, normalised.Replace('/', Path.DirectorySeparatorChar)));
        return fullPath.StartsWith(root, StringComparison.Ordinal) ? fullPath : null;
    }

    private async Task<ContentDocument> ReadAsync(ContentPageReadModel page, string filePath, CancellationToken cancellationToken)
    {
        var text = await File.ReadAllTextAsync(filePath, cancellationToken);
        var file = contentFileParser.Parse(text);
        var body = await contentBodyBuilder.BuildAsync(file.BodyMarkdown, new ShortCodeContext(page.UrlPath, page.GameSlug), cancellationToken);
        var modifiedOn = file.FrontMatter.Updated ?? file.FrontMatter.Published ?? page.UpdatedOn;
        return new ContentDocument(file.FrontMatter, body, page.UrlPath, modifiedOn.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Content source path {SourcePath} of {UrlPath} is outside the content folder; the page is not found.")]
    private partial void LogSourcePathOutsideRoot(string sourcePath, string urlPath);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Content file {SourcePath} of {UrlPath} cannot be read; the page is not found: {Problem}")]
    private partial void LogUnreadableFile(string sourcePath, string urlPath, string problem);
}
