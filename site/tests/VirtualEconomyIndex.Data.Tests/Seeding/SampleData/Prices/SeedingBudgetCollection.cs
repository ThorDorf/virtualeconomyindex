namespace VirtualEconomyIndex.Data.Tests.Seeding;

/// <summary>
/// Runs the timed seeding test on its own, after the parallel test classes of this project, so that the
/// DAT-033 time budget measures the seeder and not the other integration tests competing for the runner.
/// </summary>
[CollectionDefinition(Name, DisableParallelization = true)]
#pragma warning disable CA1711 // A collection definition, named like MySqlContainerCollection.
public sealed class SeedingBudgetCollection
#pragma warning restore CA1711
{
    public const string Name = "SeedingBudget";
}
