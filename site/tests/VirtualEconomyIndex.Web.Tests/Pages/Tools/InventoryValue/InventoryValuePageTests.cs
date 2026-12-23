using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Accounts;
using VirtualEconomyIndex.Ingestion.SteamInventory;
using VirtualEconomyIndex.Web.Pages.Tools.InventoryValue;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.InventoryValue;

/// <summary>The page of task TLS-016 with a fake store and a fake Steam. The inventory is the worked example of the product specification, section 5.5.</summary>
public sealed class InventoryValuePageTests : IDisposable
{
    private const string PagePath = "/cs2/tools/inventory-value/";
    private const string Identifier = "76561190000000001";
    private const string Token = "ABCDEFGHJKLMNPQRSTUVWX";
    private const string ResultPath = PagePath + "?result=" + Token;

    private readonly HostingWebApplicationFactory hostingFactory = new();
    private readonly RequestStore store = new();
    private readonly SteamClient steam = new();
    private readonly List<IDisposable> disposables = [];

    public void Dispose()
    {
        disposables.ForEach(disposable => disposable.Dispose());
        hostingFactory.Dispose();
    }

    [Fact]
    public async Task Switched_off_there_is_no_page()
    {
        using var response = await CreateClient(isEnabled: false).GetAsync(PagePath);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task The_bare_page_offers_the_form_and_its_explanation()
    {
        var (response, document) = await GetAsync(PagePath);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(document.QuerySelector("main form[method=get] input[name=profile]"));
        Assert.Contains("$33.00", document.QuerySelector("main")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_entered_profile_leads_to_an_address_without_it()
    {
        var (response, _) = await GetAsync(PagePath + "?profile=" + Identifier);

        Assert.Equal(HttpStatusCode.SeeOther, response.StatusCode);
        Assert.Equal(ResultPath, response.Headers.Location!.OriginalString);
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Theory]
    [InlineData(InventoryFetchRequestStatus.ProfileInvalid, "Enter a Steam profile address")]
    [InlineData(InventoryFetchRequestStatus.VisitorLimitReached, "You have valued 5 profiles")]
    public async Task A_refused_profile_is_explained_at_the_field(InventoryFetchRequestStatus status, string message)
    {
        store.Refusal = status;

        var (response, document) = await GetAsync(PagePath + "?profile=nonsense");

        AssertPrivate(response, document);
        Assert.Equal(["profile"], document.InvalidFields());
        Assert.Contains(message, document.QuerySelector("main form")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_first_view_of_a_result_says_what_happens_and_the_next_request_reads()
    {
        var (waiting, document) = await GetAsync(ResultPath);
        AssertPrivate(waiting, document);
        Assert.Equal($"0;url=?result={Token}&read=1", Assert.Single(waiting.Headers.GetValues("Refresh")));
        Assert.Equal(0, steam.ReadCount);

        var (read, _) = await GetAsync(ResultPath + "&read=1");
        Assert.Equal(HttpStatusCode.SeeOther, read.StatusCode);
        Assert.Equal(ResultPath, read.Headers.Location!.OriginalString);

        var (_, _) = await GetAsync(ResultPath + "&read=1");
        Assert.Equal(1, steam.ReadCount);
    }

    [Fact]
    public async Task A_result_shows_the_worked_example()
    {
        await GetAsync(ResultPath + "&read=1");

        var (response, document) = await GetAsync(ResultPath);

        AssertPrivate(response, document);
        Assert.False(response.Headers.Contains("Refresh"));
        Assert.Contains("$33.00", document.QuerySelector(".item-stage")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("4 items: 3 with a price, 1 without", ToolPageReader.Collapse(document.QuerySelector(".item-stage")!.TextContent), StringComparison.Ordinal);
        Assert.Equal(3, document.QuerySelectorAll("table tbody tr").Length);
        Assert.Equal("/cs2/items/skin/", document.QuerySelector("table tbody a")!.GetAttribute("href"));
        Assert.DoesNotContain(Identifier, document.DocumentElement.OuterHtml, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(SteamInventoryStatus.PrivateInventory, "This inventory is private")]
    [InlineData(SteamInventoryStatus.NotFound, "No such Steam profile")]
    [InlineData(SteamInventoryStatus.SourceUnavailable, "Steam did not answer")]
    public async Task A_read_without_a_result_says_why_and_offers_the_form_again(SteamInventoryStatus status, string heading)
    {
        steam.Status = status;
        await GetAsync(ResultPath + "&read=1");

        var (response, document) = await GetAsync(ResultPath);

        AssertPrivate(response, document);
        Assert.Equal(heading, document.QuerySelector("h1")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector("form input[name=profile]"));
    }

    [Fact]
    public async Task While_another_inventory_is_read_the_visitor_is_told_to_wait_and_steam_is_not_asked()
    {
        steam.Gate = new TaskCompletionSource();
        var client = CreateClient();
        var first = client.GetAsync(ResultPath + "&read=1");
        await steam.Started.Task.WaitAsync(TimeSpan.FromSeconds(30));

        using var second = await client.GetAsync(ResultPath + "&read=1");
        var document = new HtmlParser().ParseDocument(await second.Content.ReadAsStringAsync());
        steam.Gate.SetResult();
        using var firstResponse = await first;

        Assert.Equal("One moment, you are next", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.Equal($"5;url=?result={Token}&read=1", Assert.Single(second.Headers.GetValues("Refresh")));
        Assert.Equal(HttpStatusCode.SeeOther, firstResponse.StatusCode);
        Assert.Equal(1, steam.ReadCount);
    }

    [Fact]
    public async Task An_unknown_result_is_not_found()
    {
        var (response, _) = await GetAsync(PagePath + "?result=unknown");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static void AssertPrivate(HttpResponseMessage response, IHtmlDocument document)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl!.NoStore);
        Assert.Equal("noindex, nofollow", document.QuerySelector("meta[name=robots]")!.GetAttribute("content"));
    }

    private async Task<(HttpResponseMessage Response, IHtmlDocument Document)> GetAsync(string path)
    {
        var response = await CreateClient().GetAsync(path);
        disposables.Add(response);
        return (response, new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync()));
    }

    private HttpClient CreateClient(bool isEnabled = true)
    {
        var factory = hostingFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IGameListQuery>();
            services.AddSingleton<IGameListQuery>(new FakeGameListQuery(new GameListEntryReadModel(7, "cs2", "Counter-Strike 2", "CS2", 10)));
            services.RemoveAll<IInventoryFetchRequestService>();
            services.AddSingleton<IInventoryFetchRequestService>(store);
            services.RemoveAll<ISteamInventoryClient>();
            services.AddSingleton<ISteamInventoryClient>(steam);
            if (isEnabled)
            {
                services.AddSingleton<IToolDescriptor, InventoryValueToolDescriptor>();
            }
        }));
        disposables.Add(factory);
        return factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
    }

    private sealed class SteamClient : ISteamInventoryClient
    {
        public SteamInventoryStatus Status { get; set; } = SteamInventoryStatus.Done;

        public TaskCompletionSource? Gate { get; set; }

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int ReadCount { get; private set; }

        public async Task<SteamInventoryFetchResult> FetchAsync(string steamIdentifier, string gameSlug, CancellationToken cancellationToken)
        {
            ReadCount++;
            Started.TrySetResult();
            await (Gate?.Task ?? Task.CompletedTask);
            return new SteamInventoryFetchResult(
                Status,
                Status == SteamInventoryStatus.Done ? [new("Case", 2), new("Skin", 1), new("Sticker", 1)] : []);
        }

        public Task<SteamProfileLookupResult> ResolveProfileNameAsync(string profileName, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class RequestStore : IInventoryFetchRequestService
    {
        private InventoryFetchResult result = new(InventoryImportStatus.Queued, Identifier, null, null, []);

        public InventoryFetchRequestStatus Refusal { get; set; } = InventoryFetchRequestStatus.Accepted;

        public Task<InventoryFetchRequestResult> RequestAsync(string gameSlug, string? profileText, string clientAddressHash, CancellationToken cancellationToken) =>
            Task.FromResult(new InventoryFetchRequestResult(Refusal, Refusal == InventoryFetchRequestStatus.Accepted ? Token : null));

        public Task<InventoryFetchResult?> GetAsync(string resultToken, CancellationToken cancellationToken) =>
            Task.FromResult(resultToken == Token ? result : null);

        public Task<IReadOnlyList<InventoryLine>?> FindRecentAsync(string gameSlug, string steamIdentifier, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<InventoryLine>?>(null);

        public Task CompleteAsync(string resultToken, InventoryImportStatus status, string? steamIdentifier, IReadOnlyList<InventoryLine> lines, CancellationToken cancellationToken)
        {
            result = new InventoryFetchResult(status, steamIdentifier, null, new DateTime(2026, 12, 23, 8, 0, 0, DateTimeKind.Utc), lines);
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<InventoryHoldingReadModel>> ReadHoldingsAsync(string gameSlug, IReadOnlyList<InventoryLine> lines, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<InventoryHoldingReadModel>>(lines.Select(line => line.MarketHashName switch
            {
                "Case" => new InventoryHoldingReadModel("Case", line.Quantity) { ItemSlug = "case", CategoryName = "Cases", ReferencePrice = 0.90m },
                "Skin" => new InventoryHoldingReadModel("Skin", line.Quantity) { ItemSlug = "skin", CategoryName = "Rifles", ReferencePrice = 31.20m },
                _ => new InventoryHoldingReadModel(line.MarketHashName, line.Quantity),
            }).ToList());
    }
}
