using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.Discovery;

public sealed class ToolsSitemapSectionProviderTests
{
    private sealed record DatedDescriptor(string GameSlug, string ToolSlug, int Order, DateOnly LastModifiedOn) : IToolDescriptor
    {
        public string TitleResourceKey => "Title";

        public string SummaryResourceKey => "Summary";

        public Type ResourceType => typeof(ToolShared);

    }

    private static readonly DatedDescriptor SteamFee = new("cs2", "steam-fee-calculator", 10, new DateOnly(2026, 12, 19));
    private static readonly DatedDescriptor FloatRanges = new("cs2", "float-ranges", 20, new DateOnly(2026, 12, 12));

    private static async Task<List<SitemapUrl>> ReadFileAsync(ToolsSitemapSectionProvider provider, string fileName)
    {
        var urls = new List<SitemapUrl>();
        await foreach (var url in provider.GetUrlsAsync(fileName, CancellationToken.None))
        {
            urls.Add(url);
        }

        return urls;
    }

    private static readonly GameListEntryReadModel[] ReleasedGames =
    [
        new(1, "cs2", "Counter-Strike 2", "CS2", 10),
        new(2, "rust", "Rust", "Rust", 10),
    ];

    private static ToolsSitemapSectionProvider Create(IReadOnlyList<IToolDescriptor> descriptors) => new(descriptors, new FakeGameListQuery(ReleasedGames));

    [Fact]
    public void Section_name_is_tools()
    {
        var provider = Create([]);

        Assert.Equal("tools", provider.SectionName);
    }

    [Fact]
    public async Task Two_tools_give_the_hub_and_both_tool_pages_with_midnight_last_modified_times()
    {
        var provider = Create([SteamFee, FloatRanges]);

        var urls = await ReadFileAsync(provider, "tools.xml");

        Assert.Equal(3, urls.Count);
        Assert.Equal("/cs2/tools/", urls[0].Path);
        Assert.Equal(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc), urls[0].LastModifiedUtc);
        Assert.Equal("/cs2/tools/steam-fee-calculator/", urls[1].Path);
        Assert.Equal(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc), urls[1].LastModifiedUtc);
        Assert.Equal("/cs2/tools/float-ranges/", urls[2].Path);
        Assert.Equal(new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Utc), urls[2].LastModifiedUtc);
    }

    [Fact]
    public async Task The_single_file_is_dated_by_the_newest_tool_change()
    {
        var provider = Create([SteamFee, FloatRanges]);

        var files = await provider.GetFilesAsync(CancellationToken.None);

        var file = Assert.Single(files);
        Assert.Equal("tools.xml", file.FileName);
        Assert.Equal(new DateTime(2026, 12, 19, 0, 0, 0, DateTimeKind.Utc), file.LastModifiedUtc);
    }

    [Fact]
    public async Task Without_tools_there_is_no_file()
    {
        var provider = Create([]);

        Assert.Empty(await provider.GetFilesAsync(CancellationToken.None));
    }

    [Fact]
    public async Task An_unknown_file_name_gives_no_urls()
    {
        var provider = Create([SteamFee]);

        Assert.Empty(await ReadFileAsync(provider, "static-1.xml"));
    }

    [Fact]
    public async Task Each_game_with_a_tool_gets_its_own_hub()
    {
        var rust = new DatedDescriptor("rust", "trade-calculator", 10, new DateOnly(2026, 12, 15));
        var provider = Create([SteamFee, rust]);

        var urls = await ReadFileAsync(provider, "tools.xml");

        Assert.Equal(["/cs2/tools/", "/cs2/tools/steam-fee-calculator/", "/rust/tools/", "/rust/tools/trade-calculator/"], urls.Select(url => url.Path));
        Assert.Equal(new DateTime(2026, 12, 15, 0, 0, 0, DateTimeKind.Utc), urls[2].LastModifiedUtc);
    }
}
