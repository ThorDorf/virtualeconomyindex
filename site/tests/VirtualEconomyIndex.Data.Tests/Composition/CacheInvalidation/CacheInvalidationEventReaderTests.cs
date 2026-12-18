using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Composition.CacheInvalidation;
using VirtualEconomyIndex.Data.Tests.Fixture;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Composition.CacheInvalidation;

/// <summary>FND-026 step 5: the reader against the migrated MySQL container.</summary>
[Collection(MySqlContainerCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CacheInvalidationEventReaderTests : IAsyncLifetime
{
    private readonly MySqlContainerFixture fixture;

    public CacheInvalidationEventReaderTests(MySqlContainerFixture fixture)
    {
        this.fixture = fixture;
    }

    public Task InitializeAsync() => ClearAsync();

    public Task DisposeAsync() => ClearAsync();

    [Fact]
    public async Task AnEmptyTableHasNewestIdentifierZero()
    {
        await using var context = fixture.CreateContext();
        var reader = new CacheInvalidationEventReader(context);

        Assert.Equal(0, await reader.ReadNewestIdentifierAsync(CancellationToken.None));
        Assert.Empty(await reader.ReadAfterAsync(0, 10, CancellationToken.None));
    }

    [Fact]
    public async Task InsertedRowsAreReadAfterAnIdentifierInOrderAndLimited()
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlAsync(
            $"INSERT INTO cache_invalidation_events (created_at_utc, tag, purges_edge, edge_purged_at_utc) VALUES ('2027-01-01 00:00:00', 'content', 1, NULL), ('2027-01-01 00:00:01', 'home', 0, NULL), ('2027-01-01 00:00:02', 'item:7', 0, NULL)");
        var reader = new CacheInvalidationEventReader(context);

        var newest = await reader.ReadNewestIdentifierAsync(CancellationToken.None);
        var all = await reader.ReadAfterAsync(0, 10, CancellationToken.None);
        var limited = await reader.ReadAfterAsync(all[0].Identifier, 1, CancellationToken.None);

        Assert.Equal(["content", "home", "item:7"], all.Select(invalidation => invalidation.Tag));
        Assert.Equal(all[^1].Identifier, newest);
        Assert.True(all[0].PurgesEdge);
        Assert.Null(all[0].EdgePurgedAtUtc);
        Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0), all[0].CreatedAtUtc);
        Assert.Equal("home", Assert.Single(limited).Tag);
    }

    private async Task ClearAsync()
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlAsync($"DELETE FROM cache_invalidation_events");
    }
}
