using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Items.Surprise;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Surprise;

public sealed class SurpriseMeEndpointTests
{
    [Fact]
    public async Task It_leads_to_different_items_of_the_pool()
    {
        var addresses = new HashSet<string>(StringComparer.Ordinal);
        for (var attempt = 0; attempt < 200; attempt++)
        {
            var result = await SurpriseMeEndpointModule.HandleAsync("cs2", new DefaultHttpContext(), new FakeQuery("one", "two", "three"));
            addresses.Add(Assert.IsType<RedirectHttpResult>(result).Url);
        }

        Assert.Equal(["/cs2/items/one/", "/cs2/items/three/", "/cs2/items/two/"], addresses.Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Without_an_item_it_leads_to_the_game_hub()
    {
        var result = await SurpriseMeEndpointModule.HandleAsync("cs2", new DefaultHttpContext(), new FakeQuery());
        Assert.Equal("/cs2/", Assert.IsType<RedirectHttpResult>(result).Url);
    }

    private sealed class FakeQuery(params string[] slugs) : ISurpriseItemQuery
    {
        public Task<IReadOnlyList<string>> GetItemSlugsAsync(string gameSlug, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<string>>(slugs);
    }
}
