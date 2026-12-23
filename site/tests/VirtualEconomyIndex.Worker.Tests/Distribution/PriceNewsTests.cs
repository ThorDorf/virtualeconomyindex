using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Worker.Distribution.Core;
using VirtualEconomyIndex.Worker.Distribution.PriceNews;
using VirtualEconomyIndex.Worker.Scheduling;

namespace VirtualEconomyIndex.Worker.Tests.Distribution;

public sealed class PriceNewsTests : IDisposable
{
    private static readonly PriceNewsGameOptions Game = new() { Hashtag = "CS2" };

    private readonly FakeTimeProvider clock = new(new DateTimeOffset(2026, 12, 23, 12, 0, 0, TimeSpan.Zero));
    private readonly FakeRasteriser rasteriser = new();
    private readonly FakePlanner planner = new();
    private readonly List<PriceMove> moves = [];
    private readonly HashSet<string> recentPaths = [];
    private readonly ServiceProvider localisation = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = "Resources")
        .BuildServiceProvider();

    public void Dispose() => localisation.Dispose();

    [Theory]
    [InlineData(230)]
    [InlineData(270)]
    [InlineData(900)]
    public async Task AListIsShortenedByWholeLinesAndAlwaysShowsBothDirections(int maximumLength)
    {
        AddGame("cs2", "Souvenir M4A1-S | Welcome to the Jungle (Factory New) number");
        var content = await Writer().WriteTopMoversAsync([.. moves.Take(3)], [.. moves.Skip(3)], Game, CancellationToken.None);

        var text = content.Text(maximumLength);

        Assert.True(text.Length <= maximumLength, text);
        Assert.Equal(text.Count(character => character == '▲'), text.Count(character => character == '▼'));
        Assert.Contains("▲", text, StringComparison.Ordinal);
        Assert.EndsWith("#CS2", text, StringComparison.Ordinal);
        Assert.Equal("/cs2/movers/gainers/", content.TargetPath);
    }

    [Theory]
    [InlineData(12, "Case went up 5% in 24 hours and costs $12 now.\nThat is its highest price in 90 days.\n\n#CS2")]
    [InlineData(8, "Case went up 5% in 24 hours and costs $8 now.\n90 days ago it was about $9.\n\n#CS2")]
    [InlineData(4, "Case went up 5% in 24 hours and costs $4 now.\nThat is its lowest price in 90 days.\n\n#CS2")]
    public async Task ASingleItemSaysWhereItsPriceStands(int price, string expected)
    {
        var move = new PriceMove("cs2", "Counter-Strike 2", "USD", MoversDirection.Gainers, 1, "Case", "/cs2/cases/case/", price, 5);

        var content = await Writer().WriteSingleItemAsync(move, [9, 5, 11], 90, Game, CancellationToken.None);

        Assert.Equal(expected, content.Text(230));
        Assert.Equal("SingleItem:cs2:2026-12-23", content.DeduplicationKey);
    }

    [Fact]
    public async Task EveryGameGetsItsListBeforeAnyItemGetsAPostOfItsOwn()
    {
        AddGame("cs2", "Item");
        AddGame("osrs", "Item");
        AddGame("unknown", "Item");

        for (var run = 0; run < 6; run++)
        {
            await RunAsync();
        }

        Assert.Equal(["TopMovers:cs2:2026-12-23", "TopMovers:osrs:2026-12-23", "SingleItem:cs2:2026-12-23", "SingleItem:osrs:2026-12-23"], planner.Keys);
    }

    [Fact]
    public async Task AnItemIsNotShownAgainWithinTwoWeeks()
    {
        AddGame("cs2", "Item");
        recentPaths.UnionWith(moves.Where(move => move.Rises).Select(move => move.PagePath));
        await RunAsync();
        await RunAsync();

        Assert.Contains("fell", planner.Contents[^1].Text(230), StringComparison.Ordinal);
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
        AddGame("cs2", "★ Knife <&> 龍");
        await Writer().WriteTopMoversAsync([.. moves.Take(3)], [.. moves.Skip(3)], Game, CancellationToken.None);

        Assert.Contains("Knife &lt;&amp;&gt;", rasteriser.Svg, StringComparison.Ordinal);
        Assert.DoesNotContain("★", rasteriser.Svg, StringComparison.Ordinal);
        Assert.DoesNotContain("龍", rasteriser.Svg, StringComparison.Ordinal);
    }

    private void AddGame(string slug, string itemName)
    {
        for (var index = 0; index < 6; index++)
        {
            var rises = index < 3;
            moves.Add(new PriceMove(slug, slug, "USD", rises ? MoversDirection.Gainers : MoversDirection.Losers, index + 1, $"{itemName} {index}", $"/{slug}/items/item-{index}/", 10 + index, rises ? 20 - index : -10 + index));
        }
    }

    private PriceNewsWriter Writer() => new(localisation.GetRequiredService<IStringLocalizer<PriceNewsText>>(), new FakePrices(), rasteriser, clock);

    private Task<JobStepResult> RunAsync()
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var options = Options.Create(new PriceNewsOptions { Games = { ["cs2"] = Game, ["osrs"] = Game } });
        return new PriceNewsPostJob(new FakeReader(moves), new FakeHistory(), Writer(), planner, planner, new FakeItemLog(recentPaths), options, clock)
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
