namespace VirtualEconomyIndex.Worker.Tests.Scheduling.Running;

[CollectionDefinition(Name)]
public sealed class JobDatabaseDefinition : ICollectionFixture<JobDatabaseFixture>
{
    public const string Name = "Job runner MySQL container";
}
