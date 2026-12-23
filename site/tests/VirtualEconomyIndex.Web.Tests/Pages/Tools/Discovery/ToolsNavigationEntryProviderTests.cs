using Microsoft.Extensions.Logging.Abstractions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.Discovery;

public sealed class ToolsNavigationEntryProviderTests
{
    private sealed record NamedDescriptor(string GameSlug, string ToolSlug, string TitleResourceKey, int Order) : IToolDescriptor
    {
        public string SummaryResourceKey => "Summary";

        public Type ResourceType => typeof(ToolShared);

        public DateOnly LastModifiedOn => new(2026, 12, 19);
    }

    private static readonly GameListEntryReadModel[] ReleasedGames =
    [
        new(1, "cs2", "Counter-Strike 2", "CS2", 10),
        new(2, "rust", "Rust", "Rust", 10),
    ];

    private static ToolsNavigationEntryProvider Create(IReadOnlyList<IToolDescriptor> descriptors) => new(descriptors, new FakeGameListQuery(ReleasedGames), NullLogger<ToolsNavigationEntryProvider>.Instance);

    [Fact]
    public async Task Without_tools_no_entry_exists()
    {
        var provider = Create([]);

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        Assert.Empty(entries);
    }

    [Fact]
    public async Task One_tool_of_the_header_game_adds_the_header_entry_to_its_hub()
    {
        var provider = Create([new NamedDescriptor("cs2", "steam-fee-calculator", "SteamFeeTitle", 10)]);

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        var entry = Assert.Single(entries, entry => entry.Area == NavigationArea.Header);
        Assert.Equal("Tools", entry.LabelResourceKey);
        Assert.Equal(typeof(ToolsNavigation), entry.ResourceType);
        Assert.Equal("/cs2/tools/", entry.Path);
        Assert.Equal(50, entry.Order);
        Assert.Null(entry.ParentPath);
        Assert.Single(entries, entry => entry.Area == NavigationArea.Footer);
    }

    [Fact]
    public async Task Two_tools_add_one_footer_entry_each_under_the_hub_with_their_order()
    {
        var provider = Create(
        [
            new NamedDescriptor("cs2", "float-ranges", "FloatRangesTitle", 20),
            new NamedDescriptor("cs2", "steam-fee-calculator", "SteamFeeTitle", 10),
        ]);

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        Assert.Equal(3, entries.Count);
        var footer = entries.Where(entry => entry.Area == NavigationArea.Footer).ToList();
        Assert.Equal(2, footer.Count);
        var steamFee = Assert.Single(footer, entry => entry.Path == "/cs2/tools/steam-fee-calculator/");
        Assert.Equal("SteamFeeTitle", steamFee.LabelResourceKey);
        Assert.Equal(10, steamFee.Order);
        Assert.Equal("/cs2/tools/", steamFee.ParentPath);
        Assert.Equal(typeof(ToolShared), steamFee.ResourceType);
        var floatRanges = Assert.Single(footer, entry => entry.Path == "/cs2/tools/float-ranges/");
        Assert.Equal("FloatRangesTitle", floatRanges.LabelResourceKey);
        Assert.Equal(20, floatRanges.Order);
        Assert.Equal("/cs2/tools/", floatRanges.ParentPath);
    }

    [Fact]
    public async Task Every_released_game_has_its_own_entries_and_only_those_of_the_header_game_stand_on_every_page()
    {
        var provider = Create(
        [
            new NamedDescriptor("cs2", "what-if", "WhatIf", 1),
            new NamedDescriptor("rust", "what-if", "WhatIf", 1),
            new NamedDescriptor("not-released", "what-if", "WhatIf", 1),
        ]);

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        Assert.Equal(["/cs2/tools/", "/rust/tools/"], entries.Where(entry => entry.Area == NavigationArea.Header).Select(entry => entry.Path));
        Assert.All(entries, entry => Assert.Equal(entry.Path.StartsWith("/rust/", StringComparison.Ordinal), entry.IsOnlyInItsGame));
    }
}
