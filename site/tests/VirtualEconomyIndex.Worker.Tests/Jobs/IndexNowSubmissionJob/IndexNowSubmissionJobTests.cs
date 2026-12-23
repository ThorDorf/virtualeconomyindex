using System.Net;
using System.Text.Json;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Worker.Jobs.IndexNowSubmissionJob;
using static VirtualEconomyIndex.Worker.Tests.Jobs.IndexNowSubmissionJob.IndexNowSubmissionTestSupport;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.IndexNowSubmissionJob;

/// <summary>ING-043 rule 13 unit tests with a stub handler and an in-memory store.</summary>
public sealed class IndexNowSubmissionJobTests
{
    private static FakeIndexNowSubmissionStore StoreWithPages(params string[] paths)
    {
        var store = new FakeIndexNowSubmissionStore();
        for (var index = 0; index < paths.Length; index++)
        {
            store.Pages.Add(new FakeIndexNowPage(index + 1, paths[index]) { ContentChangedAtUtc = Now.AddHours(-paths.Length + index) });
        }

        return store;
    }

    [Fact]
    public async Task TheRequestIsOnePostWithHostKeyKeyLocationAndAbsoluteUrls()
    {
        var store = StoreWithPages("/cs2/items/ak-47-redline/", "/cs2/cases/");
        var handler = new StubHandler(HttpStatusCode.OK);

        var result = await CreateJob(store, handler, LoadOptions(), Now).RunStepAsync(Context(Now), CancellationToken.None);

        var request = Assert.Single(handler.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal("https://api.indexnow.org/indexnow", request.Address!.ToString());
        using var document = JsonDocument.Parse(request.Body);
        Assert.Equal("virtualeconomyindex.com", document.RootElement.GetProperty("host").GetString());
        Assert.Equal(Key, document.RootElement.GetProperty("key").GetString());
        Assert.Equal($"https://virtualeconomyindex.com/{Key}.txt", document.RootElement.GetProperty("keyLocation").GetString());
        Assert.Equal(
            ["https://virtualeconomyindex.com/cs2/items/ak-47-redline/", "https://virtualeconomyindex.com/cs2/cases/"],
            document.RootElement.GetProperty("urlList").EnumerateArray().Select(element => element.GetString()!).ToArray());
        Assert.True(result.IsComplete);
        Assert.Equal(2, result.ProcessedCount);
    }

    [Fact]
    public async Task AnotherDatabaseThanTheLiveOneSendsNothing()
    {
        var store = new FakeIndexNowSubmissionStore { DatabaseName = "virtualeconomyindex" };
        store.Pages.Add(new FakeIndexNowPage(1, "/a/"));
        var handler = new StubHandler(HttpStatusCode.OK);

        await CreateJob(store, handler, LoadOptions(), Now).RunStepAsync(Context(Now), CancellationToken.None);

        Assert.Empty(handler.Requests);
        Assert.Null(store.Pages[0].SubmittedAtUtc);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK)]
    [InlineData(HttpStatusCode.Accepted)]
    public async Task StatusOkOrAcceptedMarksTheWholeBatchAtTheCurrentTime(HttpStatusCode status)
    {
        var store = StoreWithPages("/a/", "/b/");

        await CreateJob(store, new StubHandler(status), LoadOptions(), Now).RunStepAsync(Context(Now), CancellationToken.None);

        Assert.All(store.Pages, page => Assert.Equal(Now, page.SubmittedAtUtc));
    }

    [Fact]
    public async Task StatusTooManyRequestsMarksNothingAndCountsOneFailure()
    {
        var store = StoreWithPages("/a/", "/b/");

        var result = await CreateJob(store, new StubHandler(HttpStatusCode.TooManyRequests), LoadOptions(), Now).RunStepAsync(Context(Now), CancellationToken.None);

        Assert.All(store.Pages, page => Assert.Null(page.SubmittedAtUtc));
        Assert.True(result.IsComplete);
        Assert.Equal(1, result.FailedCount);
        Assert.Equal(0, result.ProcessedCount);
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.UnprocessableEntity)]
    public async Task StatusForbiddenOrUnprocessableThrowsTheKeyFileMessageAndMarksNothing(HttpStatusCode status)
    {
        var store = StoreWithPages("/a/");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateJob(store, new StubHandler(status), LoadOptions(), Now).RunStepAsync(Context(Now), CancellationToken.None));

        Assert.Contains("IndexNow rejected the key file", exception.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(Key, exception.Message, StringComparison.Ordinal);
        Assert.Null(store.Pages[0].SubmittedAtUtc);
    }

    [Fact]
    public async Task AnyOtherStatusThrowsAndMarksNothing()
    {
        var store = StoreWithPages("/a/");

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateJob(store, new StubHandler(HttpStatusCode.InternalServerError), LoadOptions(), Now).RunStepAsync(Context(Now), CancellationToken.None));

        Assert.Null(store.Pages[0].SubmittedAtUtc);
    }

    [Fact]
    public async Task APageSubmittedTodayIsNotSentAgainAfterASecondChangeButIsSentTomorrow()
    {
        var store = StoreWithPages("/a/");
        var handler = new StubHandler(HttpStatusCode.OK);
        await CreateJob(store, handler, LoadOptions(), Now).RunStepAsync(Context(Now), CancellationToken.None);

        store.Pages[0].ContentChangedAtUtc = Now.AddHours(3);
        await CreateJob(store, handler, LoadOptions(), Now.AddHours(4)).RunStepAsync(Context(Now.AddHours(4)), CancellationToken.None);
        Assert.Single(handler.Requests);

        await CreateJob(store, handler, LoadOptions(), Now.AddDays(1)).RunStepAsync(Context(Now.AddDays(1)), CancellationToken.None);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task AnUnchangedPageIsNotSentAgainTheNextDay()
    {
        var store = StoreWithPages("/a/");
        var handler = new StubHandler(HttpStatusCode.OK);
        await CreateJob(store, handler, LoadOptions(), Now).RunStepAsync(Context(Now), CancellationToken.None);

        var result = await CreateJob(store, handler, LoadOptions(), Now.AddDays(1)).RunStepAsync(Context(Now.AddDays(1)), CancellationToken.None);

        Assert.Single(handler.Requests);
        Assert.Equal(0, result.ProcessedCount);
    }

    [Fact]
    public async Task OnlyIndexablePagesAndReleasedNoIndexPagesAreSentOldestChangeFirstUpToTheLimit()
    {
        var store = new FakeIndexNowSubmissionStore();
        store.Pages.Add(new FakeIndexNowPage(1, "/hidden/") { State = IndexState.Hidden });
        store.Pages.Add(new FakeIndexNowPage(2, "/never-released/") { State = IndexState.NoIndex });
        store.Pages.Add(new FakeIndexNowPage(3, "/returned/") { State = IndexState.NoIndex, ReleasedAtUtc = Now.AddDays(-3), ContentChangedAtUtc = Now.AddHours(-2) });
        store.Pages.Add(new FakeIndexNowPage(4, "/newer/") { ContentChangedAtUtc = Now.AddHours(-1) });
        store.Pages.Add(new FakeIndexNowPage(5, "/older/") { ContentChangedAtUtc = Now.AddHours(-5) });
        var options = LoadOptions();
        options.MaximumUrlsPerRequest = 2;
        var handler = new StubHandler(HttpStatusCode.OK);

        await CreateJob(store, handler, options, Now).RunStepAsync(Context(Now), CancellationToken.None);

        using var document = JsonDocument.Parse(Assert.Single(handler.Requests).Body);
        Assert.Equal(
            ["https://virtualeconomyindex.com/older/", "https://virtualeconomyindex.com/returned/"],
            document.RootElement.GetProperty("urlList").EnumerateArray().Select(element => element.GetString()!).ToArray());
    }

    [Theory]
    [InlineData(false, Key)]
    [InlineData(true, "")]
    public async Task DisabledOrWithoutAKeySendsNothing(bool enabled, string key)
    {
        var store = StoreWithPages("/a/");
        var handler = new StubHandler(HttpStatusCode.OK);

        var result = await CreateJob(store, handler, LoadOptions(enabled, key), Now).RunStepAsync(Context(Now), CancellationToken.None);

        Assert.Empty(handler.Requests);
        Assert.Null(store.Pages[0].SubmittedAtUtc);
        Assert.True(result.IsComplete);
        Assert.Equal("disabled", result.Summary);
        Assert.Equal(0, result.ProcessedCount);
        Assert.Equal(0, result.FailedCount);
    }

    [Fact]
    public async Task TheRequestNeverGoesToAGoogleEndpoint()
    {
        var store = StoreWithPages("/a/");
        var handler = new StubHandler(HttpStatusCode.OK);

        await CreateJob(store, handler, LoadOptions(), Now).RunStepAsync(Context(Now), CancellationToken.None);

        var address = Assert.Single(handler.Requests).Address!;
        Assert.DoesNotContain("google", address.Host, StringComparison.OrdinalIgnoreCase);
        Assert.True(IndexNowSubmissionJobOptions.IsAllowedEndpoint(address.ToString()));
        Assert.False(IndexNowSubmissionJobOptions.IsAllowedEndpoint("https://www.google.com/ping"));
        Assert.False(IndexNowSubmissionJobOptions.IsAllowedEndpoint("https://indexing.googleapis.com/v3/urlNotifications:publish"));
        Assert.False(IndexNowSubmissionJobOptions.IsAllowedEndpoint("http://api.indexnow.org/indexnow"));
        Assert.NotEmpty(Validate(new IndexNowSubmissionJobOptions { Endpoint = "https://www.google.com/ping" }));
    }

    private static List<System.ComponentModel.DataAnnotations.ValidationResult> Validate(IndexNowSubmissionJobOptions options)
    {
        var results = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        System.ComponentModel.DataAnnotations.Validator.TryValidateObject(options, new System.ComponentModel.DataAnnotations.ValidationContext(options), results, validateAllProperties: true);
        return results;
    }
}
