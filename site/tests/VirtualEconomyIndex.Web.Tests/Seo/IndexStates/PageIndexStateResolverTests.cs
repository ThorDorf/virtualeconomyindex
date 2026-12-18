using VirtualEconomyIndex.Data.Queries.Site;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Tests.Seo.IndexStates;

public sealed class PageIndexStateResolverTests
{
    private sealed class FakeQuery(PageIndexStateReadModel? row) : IPageIndexStateQuery
    {
        public string? RequestedPath { get; private set; }

        public Task<PageIndexStateReadModel?> GetAsync(string urlPath, CancellationToken cancellationToken)
        {
            RequestedPath = urlPath;
            return Task.FromResult(row);
        }
    }

    private static PageIndexStateReadModel Row(IndexState state) =>
        new(1, PageType.Item, null, null, "/cs2/items/ak-47/", state, true, null, null, null, false, DateTime.UnixEpoch, null);

    [Fact]
    public async Task A_missing_row_gives_hidden()
    {
        var resolver = new PageIndexStateResolver(new FakeQuery(null));

        Assert.Equal(IndexState.Hidden, await resolver.ResolveAsync("/missing/", CancellationToken.None));
    }

    [Theory]
    [InlineData(IndexState.Hidden)]
    [InlineData(IndexState.NoIndex)]
    [InlineData(IndexState.Indexable)]
    public async Task A_stored_row_gives_its_state_and_the_path_is_passed_on(IndexState state)
    {
        var query = new FakeQuery(Row(state));
        var resolver = new PageIndexStateResolver(query);

        Assert.Equal(state, await resolver.ResolveAsync("/cs2/items/ak-47/", CancellationToken.None));
        Assert.Equal("/cs2/items/ak-47/", query.RequestedPath);
    }
}
