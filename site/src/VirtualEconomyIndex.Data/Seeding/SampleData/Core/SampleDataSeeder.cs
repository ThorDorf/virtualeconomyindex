using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// Loads the deterministic sample data set (data model section 5) into an empty, migrated database: for
/// <c>--seed-sample-data</c> and for the integration test fixture.
/// </summary>
public sealed partial class SampleDataSeeder
{
    /// <summary>Seed of the random generator every part draws from.</summary>
    public const int RandomSeed = 20261216;

    private readonly VirtualEconomyIndexDbContext context;
    private readonly MySqlDataSource dataSource;
    private readonly IReadOnlyList<ISampleDataPart> parts;
    private readonly ILogger<SampleDataSeeder> logger;

    public SampleDataSeeder(
        VirtualEconomyIndexDbContext context,
        MySqlDataSource dataSource,
        IEnumerable<ISampleDataPart> parts,
        ILogger<SampleDataSeeder> logger)
    {
        ArgumentNullException.ThrowIfNull(parts);

        this.context = context;
        this.dataSource = dataSource;
        this.parts = parts.OrderBy(part => part.Order).ToList();
        this.logger = logger;
    }

    /// <summary>
    /// Runs every registered part in <see cref="ISampleDataPart.Order"/>, anchored at <paramref name="nowUtc"/> (cut to
    /// whole seconds, because every date-time column holds whole seconds). Returns <see langword="false"/> and writes
    /// nothing when <c>items</c> already has rows. A part that fails leaves what the earlier parts wrote: reset the
    /// database and seed again.
    /// </summary>
    public async Task<bool> SeedAsync(DateTime nowUtc, CancellationToken cancellationToken)
    {
        if (await context.Set<Item>().AnyAsync(cancellationToken))
        {
            LogSkipped(logger);
            return false;
        }

        var anchor = new DateTime(
            nowUtc.Ticks - (nowUtc.Ticks % TimeSpan.TicksPerSecond),
            DateTimeKind.Utc);
        var sampleContext = new SampleDataContext(context, dataSource, anchor, new Random(RandomSeed));

        foreach (var part in parts)
        {
            LogPartStarted(logger, part.GetType().Name, part.Order);
            await part.SeedAsync(sampleContext, cancellationToken);
        }

        return true;
    }

    [LoggerMessage(EventId = 1, Level = LogLevel.Information, Message = "The sample data set was not loaded because items already has rows.")]
    private static partial void LogSkipped(ILogger logger);

    [LoggerMessage(EventId = 2, Level = LogLevel.Information, Message = "Seeding sample data part {Part} (order {Order}).")]
    private static partial void LogPartStarted(ILogger logger, string part, int order);
}
