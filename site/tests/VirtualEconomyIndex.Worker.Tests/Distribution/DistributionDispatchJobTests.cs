using System.Net;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Distribution.Dispatch;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Distribution;

public sealed class DistributionDispatchJobTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("distribution-").FullName;
    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeStore store = new();
    private readonly FakeAdapter adapter = new();
    private HttpStatusCode pageStatus = HttpStatusCode.OK;
    private readonly DistributionOptions options = new() { Enabled = true, Channels = { ["Test"] = new DistributionChannelOptions { Enabled = true } } };

    public void Dispose() => Directory.Delete(folder, recursive: true);

    [Fact]
    public async Task OnePostGoesOutPerCallAndTheNextWaitsForItsTurn()
    {
        await AddPostAsync();
        await AddPostAsync();

        await RunAsync();
        Assert.Equal([DistributionPostState.Sent, DistributionPostState.Draft], store.Posts.Select(post => post.State));
        clock.Advance(TimeSpan.FromMinutes(39));
        await RunAsync();
        Assert.Equal(1, adapter.SentCount);
        clock.Advance(TimeSpan.FromMinutes(1));
        await RunAsync();
        Assert.Equal(2, adapter.SentCount);
    }

    [Fact]
    public async Task ThePauseFlagAndTheMainSwitchStopEverything()
    {
        await AddPostAsync();
        store.IsPaused = true;
        await RunAsync();
        store.IsPaused = false;
        options.Enabled = false;
        await RunAsync();

        Assert.Equal(0, adapter.SentCount);
        Assert.Equal(DistributionPostState.Draft, store.Posts[0].State);
    }

    [Fact]
    public async Task OldPricesAreNeverSent()
    {
        await AddPostAsync();
        clock.Advance(TimeSpan.FromMinutes(121));
        await RunAsync();

        Assert.Equal((DistributionPostState.Cancelled, "Expired"), (store.Posts[0].State, store.Posts[0].LastError));
    }

    [Fact]
    public async Task TheLimitOfTheDayAndASwitchedOffChannelCancelAPost()
    {
        options.Channels["Test"].MaximumPostsPerDay = 1;
        await AddPostAsync();
        await RunAsync();
        clock.Advance(TimeSpan.FromHours(1));
        await AddPostAsync();
        await RunAsync();
        Assert.Equal("DailyLimit", store.Posts[1].LastError);

        clock.Advance(TimeSpan.FromDays(1));
        options.Channels["Test"].Enabled = false;
        await AddPostAsync();
        await RunAsync();
        Assert.Equal("Disabled", store.Posts[2].LastError);
        Assert.Equal(1, adapter.SentCount);
    }

    [Fact]
    public async Task ARefusalIsTriedThreeTimesAndAnUnclearAnswerOnce()
    {
        adapter.Result = new ChannelSendResult(null, "Test answered 429", true);
        await AddPostAsync();
        await RunAsync();
        Assert.Equal(DistributionPostState.Draft, store.Posts[0].State);
        await RunAsync();
        await RunAsync();
        Assert.Equal((DistributionPostState.Failed, (byte)3), (store.Posts[0].State, store.Posts[0].AttemptCount));

        adapter.Result = new ChannelSendResult(null, "Test answered 502", false);
        await AddPostAsync();
        await RunAsync();
        Assert.Equal((DistributionPostState.Failed, (byte)1), (store.Posts[1].State, store.Posts[1].AttemptCount));
    }

    [Fact]
    public async Task APostIsMarkedBeforeItIsSentSoThatItNeverGoesOutTwice()
    {
        await AddPostAsync();
        adapter.OnSend = () => Assert.Equal((DistributionPostState.Failed, DistributionDispatchJob.Interrupted), (store.Posts[0].State, store.Posts[0].LastError));
        await RunAsync();
        Assert.Equal(1, adapter.SentCount);
    }

    [Fact]
    public async Task APostWaitsUntilItsPageAnswers()
    {
        pageStatus = HttpStatusCode.ServiceUnavailable;
        await AddPostAsync();
        await RunAsync();
        Assert.Equal((0, DistributionPostState.Draft, "The page answered 503"), (adapter.SentCount, store.Posts[0].State, store.Posts[0].LastError));

        pageStatus = HttpStatusCode.OK;
        await RunAsync();
        Assert.Equal(1, adapter.SentCount);
    }

    private DistributionImageStore Images() => new(Options.Create(options), new HostingEnvironment { ContentRootPath = folder }, clock);

    private async Task AddPostAsync()
    {
        store.Posts.Add(new DistributionPost
        {
            Identifier = store.Posts.Count + 1,
            ChannelName = "Test",
            Text = "text",
            TargetUrl = "https://virtualeconomyindex.com/cs2/",
            ImageFileName = await Images().WriteAsync("picture", [1], CancellationToken.None),
            ScheduledAtUtc = clock.GetUtcNow().UtcDateTime,
        });
    }

    private Task<JobStepResult> RunAsync()
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return new DistributionDispatchJob(store, Images(), [adapter], new PageClients(pageStatus), Options.Create(options), clock, NullLogger<DistributionDispatchJob>.Instance)
            .RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);
    }

    private sealed class PageClients(HttpStatusCode status) : HttpMessageHandler, IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status));
    }

    private sealed class FakeAdapter : IDistributionChannelAdapter
    {
        public string ChannelName => "Test";

        public bool IsConfigured => true;

        public int SentCount { get; private set; }

        public ChannelSendResult Result { get; set; } = ChannelSendResult.Sent("1");

        public Action OnSend { get; set; } = () => { };

        public Task<ChannelSendResult> SendAsync(ChannelPost post, CancellationToken cancellationToken)
        {
            OnSend();
            SentCount += Result.Succeeded ? 1 : 0;
            return Task.FromResult(Result);
        }
    }

    private sealed class FakeStore : IDistributionPostStore
    {
        public List<DistributionPost> Posts { get; } = [];

        public bool IsPaused { get; set; }

        public Task<bool> IsPausedAsync(CancellationToken cancellationToken) => Task.FromResult(IsPaused);

        public Task<int> AddAsync(IReadOnlyList<DistributionPost> posts, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<DistributionPost>> GetDueAsync(DateTime nowUtc, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DistributionPost>>([.. Posts.Where(post => post.State == DistributionPostState.Draft && post.ScheduledAtUtc <= nowUtc)]);

        public Task<int> CountSentSinceAsync(string channelName, DateTime sinceUtc, CancellationToken cancellationToken) =>
            Task.FromResult(Posts.Count(post => post.ChannelName == channelName && post.SentAtUtc >= sinceUtc));

        public Task<DateTime?> GetLastSentAtAsync(string channelName, CancellationToken cancellationToken) =>
            Task.FromResult(Posts.Where(post => post.ChannelName == channelName).Max(post => post.SentAtUtc));

        public Task<IReadOnlyList<string>> GetKeysSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task SaveAsync(CancellationToken cancellationToken) => Task.CompletedTask;
    }
}
