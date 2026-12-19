using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Worker.Jobs.CatalogueImportJobContainers;

/// <summary>A container or collection that a step of this run inserted; <c>ReleaseDetectionStep</c> records it as a game update.</summary>
/// <param name="EntityType"><c>Container</c> or <c>Collection</c>.</param>
/// <param name="SourceKey">The catalogue source key; the key of the <c>game_updates</c> row.</param>
/// <param name="Name">The display name.</param>
/// <param name="EntityIdentifier">The <c>containers</c> or <c>collections</c> identifier.</param>
/// <param name="ItemIdentifiers">The items the entity holds.</param>
public sealed record CatalogueReleaseCandidate(
    GameUpdateEntityType EntityType,
    string SourceKey,
    string Name,
    int EntityIdentifier,
    IReadOnlyList<int> ItemIdentifiers);

/// <summary>
/// What the container and collection steps inserted during one call of the job (one dependency-injection scope). The
/// steps run one after the other inside that call, so step 700 reads what steps 500 and 600 wrote.
/// </summary>
public sealed class CatalogueContainerImportLog
{
    private readonly List<CatalogueReleaseCandidate> candidates = [];

    public IReadOnlyList<CatalogueReleaseCandidate> Candidates => candidates;

    public void Add(CatalogueReleaseCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);

        candidates.Add(candidate);
    }
}
