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
    public async Task Every_game_with_tools_has_one_entry_to_its_hub_among_its_own_pages()
    {
        var provider = Create(
        [
            new NamedDescriptor("cs2", "float-ranges", "FloatRangesTitle", 20),
            new NamedDescriptor("cs2", "steam-fee-calculator", "SteamFeeTitle", 10),
            new NamedDescriptor("rust", "trade-calculator", "RustTitle", 10),
        ]);

        var entries = await provider.GetEntriesAsync(CancellationToken.None);

        Assert.Equal(
            [(NavigationArea.Game, "Tools", "/cs2/tools/", "/cs2/"), (NavigationArea.Game, "Tools", "/rust/tools/", "/rust/")],
            entries.Select(entry => (entry.Area, entry.LabelResourceKey, entry.Path, entry.ParentPath)));
        Assert.All(entries, entry => Assert.Equal(typeof(ToolsNavigation), entry.ResourceType));
    }
}
