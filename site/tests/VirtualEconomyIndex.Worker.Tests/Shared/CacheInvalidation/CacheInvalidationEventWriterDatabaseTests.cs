using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Worker.CacheInvalidation;

namespace VirtualEconomyIndex.Worker.Tests.CacheInvalidation;

/// <summary>ING-029 step 5: the writer against the migrated MySQL container.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CacheInvalidationEventWriterDatabaseTests : IAsyncLifetime
{
    private readonly DatabaseFixture fixture;

    public CacheInvalidationEventWriterDatabaseTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Three_tags_give_three_rows()
    {
        await using var provider = CreateProvider();

        await WriteAsync(provider, [CacheTags.Home, CacheTags.Content, CacheTags.Item(42)], purgesEdge: false);

        Assert.Equal(3, (await ReadRowsAsync(provider)).Count);
    }

    [Fact]
    public async Task A_second_write_adds_its_own_rows_because_the_table_has_no_unique_key()
    {
        await using var provider = CreateProvider();
        string[] tags = [CacheTags.Home, CacheTags.Content, CacheTags.Item(42)];

        await WriteAsync(provider, tags, purgesEdge: false);
        await WriteAsync(provider, tags, purgesEdge: true);

        var rows = await ReadRowsAsync(provider);
        Assert.Equal(6, rows.Count);
        Assert.Equal(3, rows.Count(row => !row.PurgesEdge));
        Assert.Equal(3, rows.Count(row => row.PurgesEdge));
        Assert.Equal(6, rows.Select(row => row.Identifier).Distinct().Count());
    }

    [Fact]
    public async Task Stored_rows_match_the_tags_the_flag_and_the_clock()
    {
        await using var provider = CreateProvider();

        await WriteAsync(provider, [CacheTags.Home, CacheTags.Item(42), CacheTags.Home], purgesEdge: true);

        var rows = await ReadRowsAsync(provider);
        Assert.Equal(["home", "item:42"], rows.Select(row => row.Tag).Order(StringComparer.Ordinal).ToArray());
        Assert.All(rows, row =>
        {
            Assert.True(row.PurgesEdge);
            Assert.Null(row.EdgePurgedAtUtc);
            Assert.Equal(DatabaseFixture.SampleNowUtc, row.CreatedAtUtc);
        });
    }

    [Fact]
    public async Task An_empty_collection_writes_no_row()
    {
        await using var provider = CreateProvider();

        await WriteAsync(provider, [], purgesEdge: false);

        Assert.Empty(await ReadRowsAsync(provider));
    }

    [Fact]
    public async Task One_call_runs_exactly_one_insert_statement()
    {
        await using var provider = CreateProvider();
        var insertsBefore = await ReadInsertStatementCountAsync();
        fixture.StatementCounter.Reset();

        await WriteAsync(provider, [CacheTags.Home, CacheTags.Content, CacheTags.Sitemap, CacheTags.Item(7)], purgesEdge: false);

        // The writer uses MySqlDataSource, which the context interceptor behind StatementCounter does not see, so the
        // server's own insert counter is the measure; the counter proves the writer ran no statement through the context.
        Assert.Equal(1, await ReadInsertStatementCountAsync() - insertsBefore);
        Assert.Equal(0, fixture.StatementCounter.Count);
    }

    private ServiceProvider CreateProvider() => fixture.CreateServiceProvider(services => services.AddCacheInvalidationEventWriter());

    private static async Task WriteAsync(ServiceProvider provider, IReadOnlyCollection<string> tags, bool purgesEdge)
    {
        await using var scope = provider.CreateAsyncScope();
        var writer = scope.ServiceProvider.GetRequiredService<ICacheInvalidationEventWriter>();
        await writer.WriteAsync(tags, purgesEdge, CancellationToken.None);
    }

    private static async Task<List<CacheInvalidationEvent>> ReadRowsAsync(ServiceProvider provider)
    {
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<VirtualEconomyIndexDbContext>();
        return await context.Set<CacheInvalidationEvent>().AsNoTracking().OrderBy(row => row.Identifier).ToListAsync();
    }

    private async Task<long> ReadInsertStatementCountAsync()
    {
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new MySqlCommand("SHOW GLOBAL STATUS LIKE 'Com_insert'", connection);
        await using var reader = await command.ExecuteReaderAsync();
        Assert.True(await reader.ReadAsync());
        return long.Parse(reader.GetString(1), System.Globalization.CultureInfo.InvariantCulture);
    }
}
