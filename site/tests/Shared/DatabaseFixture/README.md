# Database fixture

The tests that need a database share one MySQL 8.4 container per test process (`TestMySqlServer`, in memory). `DatabaseFixture`
creates a database in it and applies every migration, which is also the test that database upgrades work.

- Put the class in `[Collection(DatabaseCollection.Name)]` and take a `DatabaseFixture` in its constructor.
- The database holds only the rows of the migrations; insert what the test needs. `fixture.ResetAsync()` brings it back to that.
- `fixture.TimeProvider` is a fake clock at `DatabaseFixture.SampleNowUtc`, 2027-01-01 12:00:00 UTC. Do not advance it.
- `fixture.CreateServiceProvider(configure)` registers the context, the data source, the clock, logging and the configuration.
- Never start a container of your own: that made the tests slow in December 2026.
