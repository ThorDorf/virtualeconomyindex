using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Distribution.PriceNews;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Distribution;

public sealed class PriceNewsTests : IDisposable
{
    private static readonly PriceNewsGameOptions Game = new()
    {
        Name = "Counter-Strike 2",
        Hashtag = "CS2",
        ShowsPictures = true,
        KnownItems = ["Item 5"],
    };

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeRasteriser rasteriser = new();
    private readonly FakePlanner planner = new();
    private readonly List<PriceMove> moves = [];
    private readonly List<KnownItem> known = [];
    private readonly FakePictures pictures = new();
    private readonly HashSet<string> recentPaths = [];
    private readonly ServiceProvider localisation = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = "Resources")
        .BuildServiceProvider();

    public void Dispose() => localisation.Dispose();

    [Theory]
    [InlineData(5, PriceStoryKind.HalfPrice, -50)]
    [InlineData(20, PriceStoryKind.TwicePrice, 100)]
    [InlineData(8.5, PriceStoryKind.Lowest, -15)]
    [InlineData(13, PriceStoryKind.Highest, 30)]
    [InlineData(11.5, PriceStoryKind.SinceWeek, 15)]
    [InlineData(5.8, PriceStoryKind.SinceWeek, -42)]
    public void TheStrongestThingToSayIsTold(double price, PriceStoryKind expected, double change)
    {
        var story = PriceStory.Of((decimal)price, [10, 10, 10, 10, 10, 10, 12, 9, 10, 10, 10, 10, 10, 10, 10], 8)!;
        Assert.Equal((expected, (decimal)change), (story.Kind, Math.Round(story.ChangePercent, 1)));
    }

    [Fact]
    public void AStartOnADayWithAStrangePriceTellsNothing() => Assert.Null(PriceStory.Of(10, [20, 10, 10, 10, 10, 10, 10], -1));

    [Theory]
    [InlineData(PriceStoryKind.HalfPrice, -50, "Case has halved since September, from $10 to $5. #CS2", ">Halved<", ">since September<")]
    [InlineData(PriceStoryKind.Lowest, -10, "Case at its lowest in 90 days: $5. #CS2", ">Lowest<", ">in 90 days<")]
    [InlineData(PriceStoryKind.SinceWeek, -26.4, "Case down 26% in a week, from $10 to $5. #CS2", ">−26%<", ">in a week<")]
    [InlineData(PriceStoryKind.SinceMonth, -32, "Case down 32% since September, from $10 to $5. #CS2", ">−32%<", ">since September<")]
    public async Task TheTextAndThePictureSayTheSame(PriceStoryKind kind, double change, string expected, string statement, string period)
    {
        var content = await WriteAsync("Case", kind, change);

        Assert.Equal(expected, content.Text(230));
        Assert.Equal(expected[..^5], content.Text(expected.Length - 1));
        Assert.Equal("/cs2/cases/case/", content.TargetPath);
        Assert.All([">Case<", ">Counter-Strike 2<", statement, period, ">24 Sep: $10<", ">Now: $5<", "data:,picture"], part => Assert.Contains(part, rasteriser.Svg, StringComparison.Ordinal));
    }

    [Fact]
    public async Task AGameWithoutPermissionShowsNoPicture()
    {
        Game.ShowsPictures = false;
        await WriteAsync("Case", PriceStoryKind.Lowest, -10);
        Game.ShowsPictures = true;

        Assert.DoesNotContain("<image", rasteriser.Svg, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AnItemWhosePictureIsMissingIsNotPosted()
    {
        pictures.IsMissing = true;
        Assert.Null(await WriteAsync("Case", PriceStoryKind.Lowest, -10));
    }

    [Fact]
    public async Task ASecondPostOfTheDayHasAKeyOfItsOwn()
    {
        AddGame("cs2", "Item");
        AddGame("osrs", "Item");
        for (var run = 0; run < 5; run++)
        {
            await RunAsync(postsPerDay: 2);
        }

        Assert.Equal(["SingleItem:cs2:2026-12-23", "SingleItem:osrs:2026-12-23", "SingleItem:cs2:2026-12-23-2", "SingleItem:osrs:2026-12-23-2"], planner.Keys);
    }

    [Fact]
    public async Task AnItemIsNotShownAgainWithinTwoWeeks()
    {
        AddGame("cs2", "Item");
        recentPaths.UnionWith(moves.Where(move => move.ChangePercent > 0).Select(move => move.PagePath));
        await RunAsync();

        Assert.DoesNotContain(planner.Contents[0].TargetPath, recentPaths);
    }

    [Fact]
    public async Task WithoutAChannelNothingIsRead()
    {
        planner.HasChannel = false;
        Assert.Equal("no channel is switched on", (await RunAsync()).Summary);
    }

    [Fact]
    public async Task ThePictureLeavesOutWhatTheFontLacks()
    {
        await WriteAsync("★ Knife <&> 龍", PriceStoryKind.SinceWeek, 5);

        Assert.Contains("Knife &lt;&amp;&gt;", rasteriser.Svg, StringComparison.Ordinal);
        Assert.DoesNotContain("★", rasteriser.Svg, StringComparison.Ordinal);
        Assert.DoesNotContain("龍", rasteriser.Svg, StringComparison.Ordinal);
    }

    private void AddGame(string slug, string itemName)
    {
        for (var index = 0; index < 6; index++)
        {
            var rises = index < 3;
            moves.Add(new PriceMove(slug, "USD", index + 1, $"{itemName} {index}", $"/{slug}/items/item-{index}/", 10 + index, rises ? 20 - index : -10 + index, "https://example.com/item.png"));
        }
    }

    private async Task<DistributionPostContent> WriteAsync(string itemName, PriceStoryKind kind, double change) => (await Writer().WriteAsync(
        new PriceMove("cs2", "USD", 1, itemName, "/cs2/cases/case/", 5, 5, "https://example.com/case.png"),
        new PriceStory(kind, (decimal)change, 1, 0),
        [10, 9, 8],
        new DateTime(2026, 9, 24, 0, 0, 0, DateTimeKind.Utc),
        Game,
        CancellationToken.None))!;

    private PriceNewsWriter Writer() => new(localisation.GetRequiredService<IStringLocalizer<PriceNewsText>>(), new FakePrices(), rasteriser, pictures, clock);

    private Task<JobStepResult> RunAsync(int postsPerDay = 1)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var options = Options.Create(new PriceNewsOptions { PostsPerGamePerDay = postsPerDay, Games = { ["cs2"] = Game, ["osrs"] = Game } });
        return new PriceNewsPostJob(new FakeReader(moves), new FakeKnownItems(known), new FakeHistory(), Writer(), planner, planner, new FakeItemLog(recentPaths), options, clock)
            .RunStepAsync(new JobStepContext(1, now, now.AddSeconds(45), now, null, null), CancellationToken.None);
    }

    private sealed class FakePrices : IPriceTextFormatter
    {
        public string FormatPrice(decimal amount, string currencyCode) => FormattableString.Invariant($"${amount:0.##}");

        public string FormatChangePercent(decimal changePercent) => FormattableString.Invariant($"{changePercent:+0.#;-0.#}%");
    }

    private sealed class FakeRasteriser : ISvgRasteriser
    {
        public string Svg { get; private set; } = string.Empty;

        public Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken)
        {
            Svg = svgDocument;
            return Task.FromResult<byte[]>([1]);
        }
    }

    private sealed class FakeReader(IReadOnlyList<PriceMove> moves) : IPriceMoveReader
    {
        public Task<IReadOnlyList<PriceMove>> ReadAsync(DateTime calculatedSinceUtc, CancellationToken cancellationToken) => Task.FromResult(moves);
    }

    private sealed class FakeKnownItems(IReadOnlyList<KnownItem> items) : IKnownItemReader
    {
        public Task<IReadOnlyList<KnownItem>> ReadAsync(string gameSlug, IReadOnlyCollection<string> names, DateTime calculatedSinceUtc, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<KnownItem>>([.. items.Select(item => item with { GameSlug = gameSlug })]);
    }

    private sealed class FakePictures : IItemPictureReader
    {
        public bool IsMissing { get; set; }

        public Task<ItemPicture?> ReadAsync(string? address, int side, bool hasPixels, CancellationToken cancellationToken) =>
            Task.FromResult(address is null || IsMissing ? null : new ItemPicture("data:,picture", side, side));
    }

    private sealed class FakeItemLog(IReadOnlySet<string> paths) : ISingleItemLog
    {
        public Task<IReadOnlySet<string>> GetPathsSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken) => Task.FromResult(paths);
    }

    private sealed class FakeHistory : IPriceHistoryQuery
    {
        public Task<PriceHistoryReadModel?> GetAsync(int variantIdentifier, short? marketplaceIdentifier, DateTime fromUtc, DateTime toUtc, PriceHistoryGranularity granularity, CancellationToken cancellationToken) =>
            Task.FromResult<PriceHistoryReadModel?>(new PriceHistoryReadModel(variantIdentifier, null, granularity,
                [.. Enumerable.Range(0, 60).Select(day => new PriceHistoryPointReadModel(fromUtc.AddDays(day), 9, 9, 9, 9 + (day % 3 * 0.1m), null, false))]));
    }

    /// <summary>The planner and the log of its posts in one.</summary>
    private sealed class FakePlanner : IDistributionPostPlanner, IDistributionPostStore
    {
        public List<DistributionPostContent> Contents { get; } = [];

        public IEnumerable<string> Keys => Contents.Select(content => content.DeduplicationKey);

        public bool HasChannel { get; set; } = true;

        public Task<int> PlanAsync(DistributionPostContent content, CancellationToken cancellationToken)
        {
            Contents.Add(content);
            return Task.FromResult(1);
        }

        public void DeleteOldImages()
        {
        }

        public Task<IReadOnlyList<string>> GetKeysSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>([.. Keys.Select(key => key + ":Test:en")]);

        public Task<bool> IsPausedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> AddAsync(IReadOnlyList<DistributionPost> posts, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<DistributionPost>> GetDueAsync(DateTime nowUtc, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> CountSentSinceAsync(string channelName, DateTime sinceUtc, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DateTime?> GetLastSentAtAsync(string channelName, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task SaveAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
