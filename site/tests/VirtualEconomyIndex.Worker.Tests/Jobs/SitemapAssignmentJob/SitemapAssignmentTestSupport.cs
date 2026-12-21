using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.CacheInvalidation;
using VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.SitemapAssignmentJob;

internal static class SitemapAssignmentTestSupport
{
    /// <summary>The options exactly as the shipped fragment writes them, optionally with the file size and batch size changed.</summary>
    public static SitemapAssignmentJobOptions LoadOptions(int? maximumUrlsPerFile = null, int? batchSize = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.SitemapAssignmentJob.json"), optional: false)
            .Build();
        var options = new SitemapAssignmentJobOptions();
        configuration.GetSection(SitemapAssignmentJobOptions.SectionName).Bind(options);
        if (maximumUrlsPerFile is { } size)
        {
            options.MaximumUrlsPerFile = size;
        }

        if (batchSize is { } batch)
        {
            options.AssignmentBatchSize = batch;
        }

        return options;
    }

    public static IOptions<SitemapAssignmentJobOptions> Wrap(SitemapAssignmentJobOptions options) => Options.Create(options);
}

internal sealed class RecordingCacheInvalidationEventWriter : ICacheInvalidationEventWriter
{
    public List<(IReadOnlyCollection<string> Tags, bool PurgesEdge)> Writes { get; } = [];

    public Task WriteAsync(IReadOnlyCollection<string> tags, bool purgesEdge, CancellationToken cancellationToken)
    {
        Writes.Add((tags, purgesEdge));
        return Task.CompletedTask;
    }
}

/// <summary>An in-memory <see cref="ISitemapAssignmentStore"/> with the same rules as the SQL: only <c>Indexable</c> pages without a name are read, and a name is written only where none exists.</summary>
internal sealed class FakeSitemapAssignmentStore : ISitemapAssignmentStore
{
    public List<FakePage> Pages { get; } = [];

    public HashSet<int> PagesWithChangedDailyValue { get; } = [];

    public List<(DateOnly Yesterday, DateOnly DayBefore, DateTime TodayStartUtc)> PriceChangeCalls { get; } = [];

    public int ReadCallCount { get; private set; }

    public Task<IReadOnlyList<UnassignedPage>> ReadUnassignedPagesAsync(int afterIdentifier, int limit, CancellationToken cancellationToken)
    {
        ReadCallCount++;
        IReadOnlyList<UnassignedPage> pages =
        [
            .. Pages
                .Where(page => page.State == IndexState.Indexable && page.SitemapFileName is null && page.Identifier > afterIdentifier)
                .OrderBy(page => page.Identifier)
                .Take(limit)
                .Select(page => new UnassignedPage(page.Identifier, page.PageType, page.GameSlug, page.CohortNumber, page.ContentType)),
        ];
        return Task.FromResult(pages);
    }

    public Task<SitemapFileFill> ReadFileFillAsync(string baseName, CancellationToken cancellationToken)
    {
        var stored = Pages
            .Where(page => page.SitemapFileName is not null)
            .GroupBy(page => page.SitemapFileName!, StringComparer.Ordinal)
            .Select(group => new KeyValuePair<string, int>(group.Key, group.Count()));
        return Task.FromResult(SitemapFileNamer.FindFill(baseName, stored));
    }

    public Task<int> AssignAsync(IReadOnlyList<SitemapAssignment> assignments, CancellationToken cancellationToken)
    {
        var written = 0;
        foreach (var assignment in assignments)
        {
            var page = Pages.Single(candidate => candidate.Identifier == assignment.Identifier);
            if (page.SitemapFileName is null)
            {
                page.SitemapFileName = assignment.FileName;
                written++;
            }
        }

        return Task.FromResult(written);
    }

    public Task<PriceChangeBatch> MarkPriceChangesAsync(int afterIdentifier, int limit, DateOnly yesterday, DateOnly dayBefore, DateTime todayStartUtc, CancellationToken cancellationToken)
    {
        PriceChangeCalls.Add((yesterday, dayBefore, todayStartUtc));
        var window = Pages
            .Where(page => page.PageType is PageType.Item or PageType.Variant or PageType.Container && page.Identifier > afterIdentifier)
            .OrderBy(page => page.Identifier)
            .Take(limit)
            .ToList();
        if (window.Count == 0)
        {
            return Task.FromResult(new PriceChangeBatch(0, null));
        }

        var changed = 0;
        foreach (var page in window.Where(page => PagesWithChangedDailyValue.Contains(page.Identifier) && page.ContentChangedAtUtc < todayStartUtc))
        {
            page.ContentChangedAtUtc = todayStartUtc;
            changed++;
        }

        return Task.FromResult(new PriceChangeBatch(changed, window[^1].Identifier));
    }
}

internal sealed class FakePage(int identifier, PageType pageType)
{
    public int Identifier { get; } = identifier;

    public PageType PageType { get; } = pageType;

    public IndexState State { get; set; } = IndexState.Indexable;

    public string? GameSlug { get; init; } = "cs2";

    public short? CohortNumber { get; init; }

    public string? ContentType { get; init; }

    public string? SitemapFileName { get; set; }

    public DateTime ContentChangedAtUtc { get; set; } = new(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
}
