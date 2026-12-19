using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Testing;

namespace VirtualEconomyIndex.Data.Tests.Writers.VisitCounterWriter;

[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class VisitCounterWriterTests : IAsyncLifetime
{
    private readonly DatabaseFixture fixture;

    public VisitCounterWriterTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        await fixture.ResetAsync();
    }

    [Fact]
    public async Task FirstIncrementInsertsARowWithCountOne()
    {
        var day = new DateOnly(2027, 1, 2);
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<IVisitCounterWriter>();

        await writer.IncrementAsync(day, "Email", CancellationToken.None);

        Assert.Equal(1L, await CountAsync(day, "Email"));
    }

    [Fact]
    public async Task SecondIncrementForTheSameDayAndKeyGivesTwo()
    {
        var day = new DateOnly(2027, 1, 3);
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<IVisitCounterWriter>();

        await writer.IncrementAsync(day, "Alert", CancellationToken.None);
        await writer.IncrementAsync(day, "Alert", CancellationToken.None);

        Assert.Equal(2L, await CountAsync(day, "Alert"));
    }

    [Fact]
    public async Task AnotherKeyOrAnotherDayGetsItsOwnRow()
    {
        var day = new DateOnly(2027, 1, 4);
        var nextDay = day.AddDays(1);
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<IVisitCounterWriter>();

        await writer.IncrementAsync(day, "Extension", CancellationToken.None);
        await writer.IncrementAsync(day, "Bot", CancellationToken.None);
        await writer.IncrementAsync(nextDay, "Extension", CancellationToken.None);

        Assert.Equal(1L, await CountAsync(day, "Extension"));
        Assert.Equal(1L, await CountAsync(day, "Bot"));
        Assert.Equal(1L, await CountAsync(nextDay, "Extension"));
        Assert.Equal(3L, await ScalarAsync("SELECT COUNT(*) FROM visit_counters WHERE visit_date IN (@day, @nextDay)", ("@day", day.ToDateTime(TimeOnly.MinValue)), ("@nextDay", nextDay.ToDateTime(TimeOnly.MinValue))));
    }

    [Fact]
    public async Task TwentyParallelIncrementsForOneKeyGiveTwenty()
    {
        var day = new DateOnly(2027, 1, 5);
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<IVisitCounterWriter>();

        await Task.WhenAll(Enumerable.Range(0, 20).Select(_ => writer.IncrementAsync(day, "SignedIn", CancellationToken.None)));

        Assert.Equal(20L, await CountAsync(day, "SignedIn"));
    }

    [Fact]
    public async Task AddAsyncAddsTheCount()
    {
        var day = new DateOnly(2027, 1, 6);
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<IVisitCounterWriter>();

        await writer.AddAsync(day, "AllPageViews", 37, CancellationToken.None);
        await writer.AddAsync(day, "AllPageViews", 5, CancellationToken.None);

        Assert.Equal(42L, await CountAsync(day, "AllPageViews"));
    }

    [Fact]
    public async Task AddAsyncWithACountBelowOneWritesNothing()
    {
        var day = new DateOnly(2027, 1, 7);
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<IVisitCounterWriter>();

        await writer.AddAsync(day, "WebPush", 0, CancellationToken.None);

        Assert.Equal(0L, await ScalarAsync("SELECT COUNT(*) FROM visit_counters WHERE visit_date = @day", ("@day", day.ToDateTime(TimeOnly.MinValue))));
    }

    [Fact]
    public async Task AnEmptySourceKeyThrows()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<IVisitCounterWriter>();
        var day = new DateOnly(2027, 1, 8);

        await Assert.ThrowsAsync<ArgumentException>(() => writer.IncrementAsync(day, string.Empty, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => writer.AddAsync(day, string.Empty, 3, CancellationToken.None));
    }

    [Fact]
    public async Task ASourceKeyLongerThan32CharactersThrows()
    {
        await using var provider = CreateProvider();
        var writer = provider.GetRequiredService<IVisitCounterWriter>();
        var day = new DateOnly(2027, 1, 9);
        var tooLong = new string('x', 33);

        await Assert.ThrowsAsync<ArgumentException>(() => writer.IncrementAsync(day, tooLong, CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(() => writer.AddAsync(day, tooLong, 3, CancellationToken.None));
    }

    [Fact]
    public async Task TheTableHoldsOnlyDateKeyAndCount()
    {
        var columns = new List<string>();
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
        await using var command = new MySqlCommand(
            "SELECT column_name FROM information_schema.columns WHERE table_schema = DATABASE() AND table_name = 'visit_counters' ORDER BY ordinal_position",
            connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            columns.Add(reader.GetString(0));
        }

        string[] expectedColumns = ["visit_date", "source_key", "visit_count"];
        Assert.Equal(expectedColumns, columns);
    }

    private ServiceProvider CreateProvider() =>
        fixture.CreateServiceProvider(services => services.AddVisitCounterWriter());

    private async Task<long> CountAsync(DateOnly day, string sourceKey)
    {
        return await ScalarAsync(
            "SELECT visit_count FROM visit_counters WHERE visit_date = @day AND source_key = @sourceKey",
            ("@day", day.ToDateTime(TimeOnly.MinValue)),
            ("@sourceKey", sourceKey));
    }

    private async Task<long> ScalarAsync(string commandText, params (string Name, object Value)[] parameters)
    {
        await using var connection = fixture.CreateBulkConnection();
        await connection.OpenAsync();
#pragma warning disable CA2100 // Every caller passes a constant statement of this test class; parameters carry the values.
        await using var command = new MySqlCommand(commandText, connection);
#pragma warning restore CA2100
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        return Convert.ToInt64(await command.ExecuteScalarAsync(), System.Globalization.CultureInfo.InvariantCulture);
    }
}
