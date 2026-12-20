# Database fixture

The fixture every integration test uses: its own database on the one MySQL 8.4 container of the test process
(`TestMySqlServer`), all migrations applied, the sample data set (`docs/07-data-model.md` section 5) loaded at a fixed time.

## One server per test process

`TestMySqlServer` starts one container per test process (in memory, no disk flushes) and hands out databases with
`CreateDatabaseAsync(namePrefix)`; `DropDatabaseAsync` removes one. A test that needs MySQL never builds its own
`MySqlBuilder` container: starting a container per test class or per test was what made the integration tests take
25 minutes in continuous integration (2026-12-20).

## Opting in

The files are shared as source, not as a project reference. In the test project file add

```xml
<Import Project="../Shared/DatabaseFixture/DatabaseFixture.targets" />
```

The project must reference `VirtualEconomyIndex.Data`. Each project that imports the targets file gets its own copy of the
fixture classes, so each test assembly starts its own container.

## Using it

```csharp
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemPageQueryTests
{
    private readonly DatabaseFixture fixture;

    public ItemPageQueryTests(DatabaseFixture fixture) => this.fixture = fixture;

    [Fact]
    public async Task Finds()
    {
        await using var provider = fixture.CreateServiceProvider(services => services.AddItemPageQuery(fixture.SampleConfiguration));
        var query = provider.GetRequiredService<IItemPageQuery>();
        ...
    }
}
```

- Collection name: `DatabaseCollection.Name` (`"Database"`). All classes in it share one database.
- `DatabaseFixture.SampleNowUtc` is 2027-01-01 12:00:00 UTC; `fixture.TimeProvider` is a `FakeTimeProvider` set to it. A fake clock only moves forward and `ResetAsync` cannot set it back: do not advance the shared clock; a test that needs another time registers its own `FakeTimeProvider` in `configure`.
- `fixture.SampleConfiguration` holds the connection string, `Freshness`, `ReferencePrice`, `Movers`, `LinkGraph`, `Caching`,
  `Marketplaces`, `Plans` and `Api:Tiers` values.
- `fixture.CreateServiceProvider(configure)` registers the context (its statements are counted in `fixture.StatementCounter`),
  `MySqlDataSource`, the fake `TimeProvider`, logging and the configuration, then calls `configure`. Scopes are not validated,
  so scoped services may be resolved from the provider. Dispose the provider.
- `fixture.ResetAsync()` brings every table except `games`, `item_classes`, `currencies`, `release_cohorts` and
  `operational_flags` back to the sample data. It copies the rows back inside the server from a snapshot taken after the
  first seeding, and only for tables written to or truncated since the last reset (plus partitioned tables and tables
  whose `UPDATE_TIME` MySQL no longer knows).

## Rule for tests that write

A test class that inserts, updates or deletes rows calls `await fixture.ResetAsync()` in the disposal of its own class
fixture (`IClassFixture<T>` whose `DisposeAsync` calls it), so the next class sees the sample data again.
