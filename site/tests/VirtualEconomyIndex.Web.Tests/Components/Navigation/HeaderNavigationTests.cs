using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Tests.Components.Navigation;

public sealed class HeaderNavigationTests
{
    [Theory]
    [InlineData(null, "/cs2/ /cs2/cases/ /marketplaces/")]
    [InlineData("cs2", "/cs2/ /cs2/cases/ /marketplaces/")]
    [InlineData("gw2", "/gw2/ /marketplaces/")]
    public async Task A_page_of_another_game_links_to_its_own_hub_and_to_no_cases(string? currentGameSlug, string expected)
    {
        var entries = await new Entries().GetHeaderEntriesAsync(currentGameSlug, CancellationToken.None);

        Assert.Equal(expected, string.Join(' ', entries.Select(entry => entry.Path)));
    }

    private sealed class Entries : INavigationService
    {
        public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(NavigationArea area, CancellationToken cancellationToken)
        {
            string[] paths = area == NavigationArea.Header ? ["/cs2/", "/cs2/cases/", "/marketplaces/"] : ["/cs2/", "/gw2/"];
            return ValueTask.FromResult<IReadOnlyList<NavigationEntry>>([.. paths.Select((path, order) => new NavigationEntry(area, path, typeof(Entries), path, order, null))]);
        }
    }
}
