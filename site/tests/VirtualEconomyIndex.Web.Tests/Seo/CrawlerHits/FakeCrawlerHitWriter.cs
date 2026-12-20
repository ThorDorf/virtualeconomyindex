using VirtualEconomyIndex.Data.Writers;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

/// <summary>Records every call; can throw on <c>AddAsync</c> or block it until released.</summary>
public sealed class FakeCrawlerHitWriter : ICrawlerHitWriter
{
    private readonly Lock gate = new();

    public Dictionary<string, string> PageTypes { get; } = new(StringComparer.Ordinal);

    public List<IReadOnlyCollection<string>> PageTypeRequests { get; } = [];

    public List<IReadOnlyList<CrawlerHitAggregate>> AddCalls { get; } = [];

    public List<IReadOnlyCollection<CrawledPage>> AdvanceCalls { get; } = [];

    public int AddFailuresLeft { get; set; }

    public TaskCompletionSource? AddGate { get; set; }

    public TaskCompletionSource AddEntered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<IReadOnlyDictionary<string, string>> GetPageTypesAsync(IReadOnlyCollection<string> urlPaths, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            PageTypeRequests.Add(urlPaths.ToList());
        }

        IReadOnlyDictionary<string, string> found = urlPaths
            .Where(PageTypes.ContainsKey)
            .Distinct(StringComparer.Ordinal)
            .ToDictionary(path => path, path => PageTypes[path], StringComparer.Ordinal);
        return Task.FromResult(found);
    }

    public async Task AddAsync(IReadOnlyList<CrawlerHitAggregate> aggregates, CancellationToken cancellationToken)
    {
        AddEntered.TrySetResult();
        if (AddGate is { } addGate)
        {
            await addGate.Task;
        }

        if (AddFailuresLeft > 0)
        {
            AddFailuresLeft--;
            throw new InvalidOperationException("The database is not reachable.");
        }

        lock (gate)
        {
            AddCalls.Add(aggregates.ToList());
        }
    }

    public Task AdvanceLastCrawledAsync(IReadOnlyCollection<CrawledPage> pages, CancellationToken cancellationToken)
    {
        lock (gate)
        {
            AdvanceCalls.Add(pages.ToList());
        }

        return Task.CompletedTask;
    }
}
