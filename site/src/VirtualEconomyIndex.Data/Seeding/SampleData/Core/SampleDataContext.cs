using MySqlConnector;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// What every part of the sample data set receives: the database context, the data source for bulk statements, the
/// moment the data is anchored at, and the one random generator of the run (seeded with
/// <see cref="SampleDataSeeder.RandomSeed"/>), so that parts drawing numbers in a fixed order produce the same rows each time.
/// </summary>
public sealed record SampleDataContext(
    VirtualEconomyIndexDbContext Context,
    MySqlDataSource DataSource,
    DateTime NowUtc,
    Random Random);
