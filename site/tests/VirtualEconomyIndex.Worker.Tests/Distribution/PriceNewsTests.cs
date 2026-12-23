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
        Colour = "red",
        KnownItems = { ["Cheap Case"] = "crate-blue", ["Middle Case"] = "crate-red", ["Dear Case"] = "crate-green" },
    };

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeRasteriser rasteriser = new();
    private readonly FakePlanner planner = new();
    private readonly List<PriceMove> moves = [];
    private readonly List<KnownItem> known = [];
    private readonly HashSet<string> recentPaths = [];
    private readonly ServiceProvider localisation = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = "Resources")
        .BuildServiceProvider();

    public void Dispose() => localisation.Dispose();

    [Theory]
    [InlineData(5, 0, PriceStoryKind.HalfPrice)]
    [InlineData(20, 0, PriceStoryKind.TwicePrice)]
    [InlineData(8.5, 0, PriceStoryKind.Lowest)]
    [InlineData(12.5, 0, PriceStoryKind.Highest)]
    [InlineData(10.5, 26, PriceStoryKind.SinceYesterday)]
    [InlineData(9.5, -1, PriceStoryKind.SinceMonth)]
    public void TheStrongestThingToSayIsTold(double price, double change, PriceStoryKind expected) =>
        Assert.Equal(expected, PriceStory.Of((decimal)price, (decimal)change, [9, 10, 10, 10, 10, 10, 11, 9, 12]).Kind);

    [Theory]
    [InlineData(PriceStoryKind.HalfPrice, -50, "Case: half of the September price. $5 now. #CS2", ">Halved<")]
    [InlineData(PriceStoryKind.Lowest, -10, "Case: cheapest in 90 days. $5 now. #CS2", ">90-day low<")]
    [InlineData(PriceStoryKind.SinceYesterday, 26.4, "Case: up 26% since yesterday. $5 now. #CS2", ">+26%<")]
    [InlineData(PriceStoryKind.SinceMonth, -32, "Case: down 32% since September. $5 now. #CS2", ">−32%<")]
    public async Task AStoryIsOneSentenceAndOneStatement(PriceStoryKind kind, double change, string expected, string statement)
    {
        var move = new PriceMove("cs2", "USD", 1, "Case", "/cs2/cases/case/", 5, 5);

        var content = await Writer().WriteStoryAsync(move, new PriceStory(kind, (decimal)change, 1), [10, 9, 8], new DateTime(2026, 9, 24, 0, 0, 0, DateTimeKind.Utc), Game, CancellationToken.None);

        Assert.Equal(expected, content.Text(230));
        Assert.Equal(expected[..^5], content.Text(expected.Length - 1));
        Assert.Equal("SingleItem:cs2:2026-12-23", content.DeduplicationKey);
        Assert.Contains(statement, rasteriser.Svg, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Dragon claws", null, null)]
    [InlineData("Abyssal whip", "object:sword-violet", "whip-violet")]
    [InlineData("Rune sword (g)", null, "sword-red")]
    [InlineData("Swordfish", "https://example.com/a-green.png", null)]
    [InlineData("Dear Case", null, "crate-green")]
    public void ADrawingIsShownOnlyWhenTheNameSaysWhatTheThingIs(string itemName, string? image, string? expected) =>
        Assert.Equal(expected, Chooser().Choose(itemName, image, Game).DrawingName);

    [Fact]
    public async Task ASwapDrawsTheThingAsOftenAsItIsNamed()
    {
        var content = await Writer().WriteSwapAsync(new("cs2", "USD", 40, "Dear Case", "/dear/", 37), new("cs2", "USD", 50, "Cheap Case", "/cheap/", 3), 12, Game, CancellationToken.None);

        Assert.Equal("Dear Case or 12 × Cheap Case? #CS2", content!.Text(230));
        Assert.Equal(13, rasteriser.Svg.Split("<image").Length - 1);
    }

    [Fact]
    public async Task TheTypesTakeTurnsAndAGameGetsEachOnceADay()
    {
        AddGame("cs2", "Item");
        AddGame("osrs", "Item");
        AddGame("unknown", "Item");
        known.AddRange([new("cs2", "USD", 50, "Cheap Case", "/cheap/", 2), new("cs2", "USD", 60, "Middle Case", "/middle/", 5), new("cs2", "USD", 40, "Dear Case", "/dear/", 11)]);

        for (var run = 0; run < 8; run++)
        {
            await RunAsync();
        }

        Assert.Equal(
            ["SingleItem:cs2", "WhichCostsMore:cs2", "SingleItem:osrs", "Swap:cs2", "WhichCostsMore:osrs", "Swap:osrs"],
            planner.Keys.Select(key => key[..key.LastIndexOf(':')]));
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
        var move = new PriceMove("cs2", "USD", 1, "★ Knife <&> 龍", "/knife/", 5, 5);
        await Writer().WriteStoryAsync(move, new PriceStory(PriceStoryKind.SinceYesterday, 5, 5), [4, 5], clock.GetUtcNow().UtcDateTime, Game, CancellationToken.None);

        Assert.Contains("Knife &lt;&amp;&gt;", rasteriser.Svg, StringComparison.Ordinal);
        Assert.DoesNotContain("★", rasteriser.Svg, StringComparison.Ordinal);
        Assert.DoesNotContain("龍", rasteriser.Svg, StringComparison.Ordinal);
    }

    private void AddGame(string slug, string itemName)
    {
        for (var index = 0; index < 6; index++)
        {
            var rises = index < 3;
            moves.Add(new PriceMove(slug, "USD", index + 1, $"{itemName} {index}", $"/{slug}/items/item-{index}/", 10 + index, rises ? 20 - index : -10 + index));
        }
    }

    private PriceNewsWriter Writer() => new(localisation.GetRequiredService<IStringLocalizer<PriceNewsText>>(), new FakePrices(), rasteriser, new FakeDrawings(), Chooser(), clock);

    private static DrawingChooser Chooser() => new(Options.Create(new PriceNewsOptions { DrawingWords = { ["whip"] = ["whip"], ["sword"] = ["sword"] } }));

    private Task<JobStepResult> RunAsync(int postsPerDay = 1)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var options = Options.Create(new PriceNewsOptions { PostsPerTypeAndGamePerDay = postsPerDay, Games = { ["cs2"] = Game, ["osrs"] = Game } });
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

    private sealed class FakeDrawings : IDrawingStore
    {
        public Task<string?> ReadAsync(string drawingName, CancellationToken cancellationToken) => Task.FromResult<string?>("data:," + drawingName);
    }

    private sealed class FakeItemLog(IReadOnlySet<string> paths) : ISingleItemLog
    {
        public Task<IReadOnlySet<string>> GetPathsSinceAsync(DateTime sinceUtc, CancellationToken cancellationToken) => Task.FromResult(paths);
    }

    private sealed class FakeHistory : IPriceHistoryQuery
    {
        public Task<PriceHistoryReadModel?> GetAsync(int variantIdentifier, short? marketplaceIdentifier, DateTime fromUtc, DateTime toUtc, PriceHistoryGranularity granularity, CancellationToken cancellationToken) =>
            Task.FromResult<PriceHistoryReadModel?>(new PriceHistoryReadModel(variantIdentifier, null, granularity,
                [.. Enumerable.Range(0, 60).Select(day => new PriceHistoryPointReadModel(fromUtc.AddDays(day), 9, 9, 9, 9 + day % 3, null, false))]));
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
