using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition.Commands;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary><c>--seed-sample-data</c>: loads the sample data set into an empty migrated database (architecture section 9.1). Refuses in Production.</summary>
public sealed class SeedSampleDataHostCommand : IHostCommand
{
    public const string CommandName = "seed-sample-data";

    private readonly SampleDataSeeder seeder;
    private readonly IHostEnvironment environment;
    private readonly TimeProvider timeProvider;

    public SeedSampleDataHostCommand(SampleDataSeeder seeder, IHostEnvironment environment, TimeProvider timeProvider)
    {
        this.seeder = seeder;
        this.environment = environment;
        this.timeProvider = timeProvider;
    }

    public string Name => CommandName;

    public async Task<int> ExecuteAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        if (environment.IsProduction())
        {
            await Console.Error.WriteLineAsync("Sample data is never loaded in the Production environment.");
            return 1;
        }

        var wasSeeded = await seeder.SeedAsync(timeProvider.GetUtcNow().UtcDateTime, cancellationToken);
        await Console.Out.WriteLineAsync(wasSeeded
            ? "Sample data loaded."
            : "Sample data not loaded: the database already has items.");
        return 0;
    }
}
