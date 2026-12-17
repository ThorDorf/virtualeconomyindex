namespace VirtualEconomyIndex.Data.Composition.Migration;

/// <summary>
/// Work that runs after every migration run, still under the migration lock (for example reference data that must
/// match configuration). Register implementations as scoped services. <see cref="DatabaseMigrator"/> runs them by
/// <see cref="Order"/>, then by full type name, on every run, including runs that applied no migration, so a step
/// must be idempotent.
/// </summary>
public interface IPostMigrationStep
{
    int Order { get; }

    Task ExecuteAsync(CancellationToken cancellationToken);
}
