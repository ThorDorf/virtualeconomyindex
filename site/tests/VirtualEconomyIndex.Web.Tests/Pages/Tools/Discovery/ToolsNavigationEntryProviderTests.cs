using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Tools.Discovery;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.Discovery;

public sealed class ToolsNavigationEntryProviderTests
{
    private sealed record NamedDescriptor(string GameSlug, string ToolSlug, string TitleResourceKey, int Order) : IToolDescriptor
    {
        public string SummaryResourceKey => "Summary";

        public Type ResourceType => typeof(ToolShared);

        public IReadOnlyList<string> RelatedToolSlugs => [];

        public IReadOnlyList<string> RelatedGlossarySlugs => [];

        public string? MethodologySlug => null;

        public DateOnly LastModifiedOn => new(2026, 12, 19);
    }

    [Fact]
    public async Task Without_tools_no_entry_exists()
    {
        var provider = new ToolsNavigationEntryProvider([]);

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        Assert.Empty(entries);
    }

    [Fact]
    public async Task One_tool_of_the_header_game_adds_the_header_entry_to_its_hub()
    {
        var provider = new ToolsNavigationEntryProvider([new NamedDescriptor("cs2", "steam-fee-calculator", "SteamFeeTitle", 10)]);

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
        var provider = new ToolsNavigationEntryProvider(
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
    public async Task A_tool_of_another_game_is_placed_under_that_games_hub_and_adds_no_header_entry()
    {
        var provider = new ToolsNavigationEntryProvider([new NamedDescriptor("rust", "trade-calculator", "RustTitle", 10)]);

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        var footer = Assert.Single(entries);
        Assert.Equal(NavigationArea.Footer, footer.Area);
        Assert.Equal("/rust/tools/trade-calculator/", footer.Path);
        Assert.Equal("/rust/tools/", footer.ParentPath);
    }
}
