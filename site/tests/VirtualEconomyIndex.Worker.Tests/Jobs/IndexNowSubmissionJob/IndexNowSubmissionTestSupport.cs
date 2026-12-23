using System.Net;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;
using VirtualEconomyIndex.Worker.Scheduling;
using Job = VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob.IndexNowSubmissionJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexNowSubmissionJob;

internal static class IndexNowSubmissionTestSupport
{
    public const string Key = "0123456789abcdef0123456789abcdef";

    public static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    /// <summary>The options exactly as the shipped fragment writes them, with the switch and key set as the test needs.</summary>
    public static IndexNowSubmissionJobOptions LoadOptions(bool enabled = true, string key = Key)
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.IndexNowSubmissionJob.json"), optional: false)
            .Build();
        var options = new IndexNowSubmissionJobOptions();
        configuration.GetSection(IndexNowSubmissionJobOptions.SectionName).Bind(options);
        options.Enabled = enabled;
        options.Key = key;
        return options;
    }

    public static JobStepContext Context(DateTime startedAtUtc) =>
        new(1, startedAtUtc, startedAtUtc.AddSeconds(45), startedAtUtc, null, null);

    public static Job CreateJob(IIndexNowSubmissionStore store, StubHandler handler, IndexNowSubmissionJobOptions options, DateTime now) =>
        new(store, new StubHttpClientFactory(handler), Microsoft.Extensions.Options.Options.Create(options), new FakeTimeProvider(new DateTimeOffset(now)), Microsoft.Extensions.Logging.Abstractions.NullLogger<Job>.Instance);
}

internal sealed class StubHandler(HttpStatusCode statusCode) : HttpMessageHandler
{
    public List<(Uri? Address, string Body, HttpMethod Method)> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
        Requests.Add((request.RequestUri, body, request.Method));
        return new HttpResponseMessage(statusCode);
    }
}

internal sealed class StubHttpClientFactory(HttpMessageHandler handler) : IHttpClientFactory
{
    public HttpClient CreateClient(string name) => new(handler, disposeHandler: false);
}

/// <summary>An in-memory store with the same selection rules as the SQL.</summary>
internal sealed class FakeIndexNowSubmissionStore : IIndexNowSubmissionStore
{
    public string DatabaseName { get; init; } = "virtualeconomyindex_com_db";

    public List<FakeIndexNowPage> Pages { get; } = [];

    public Task<IReadOnlyList<IndexNowPage>> ReadPendingPagesAsync(DateTime todayStartUtc, int limit, CancellationToken cancellationToken)
    {
        IReadOnlyList<IndexNowPage> pages =
        [
            .. Pages
                .Where(page => page.SubmittedAtUtc is null || (page.ContentChangedAtUtc > page.SubmittedAtUtc && page.SubmittedAtUtc < todayStartUtc))
                .Where(page => page.State == IndexState.Indexable || (page.State == IndexState.NoIndex && page.ReleasedAtUtc is not null))
                .OrderBy(page => page.ContentChangedAtUtc)
                .ThenBy(page => page.Identifier)
                .Take(limit)
                .Select(page => new IndexNowPage(page.Identifier, page.UrlPath)),
        ];
        return Task.FromResult(pages);
    }

    public Task<int> MarkSubmittedAsync(IReadOnlyList<int> identifiers, DateTime submittedAtUtc, CancellationToken cancellationToken)
    {
        foreach (var page in Pages.Where(page => identifiers.Contains(page.Identifier)))
        {
            page.SubmittedAtUtc = submittedAtUtc;
        }

        return Task.FromResult(identifiers.Count);
    }
}

internal sealed class FakeIndexNowPage(int identifier, string urlPath)
{
    public int Identifier { get; } = identifier;

    public string UrlPath { get; } = urlPath;

    public IndexState State { get; set; } = IndexState.Indexable;

    public DateTime? ReleasedAtUtc { get; set; }

    public DateTime ContentChangedAtUtc { get; set; } = new(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc);

    public DateTime? SubmittedAtUtc { get; set; }
}
