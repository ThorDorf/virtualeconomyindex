namespace VirtualEconomyIndex.Worker.Jobs.ConnectorPollingJob.Matching;

/// <summary>Loads the lookup that matches marketplace observations to catalogue variants (architecture section 5.2, step 3).</summary>
public interface IVariantMatcher
{
    /// <summary>Loads every variant of the game that has a market hash name and every mapping of the marketplace, with two queries.</summary>
    Task<VariantMatchIndex> LoadAsync(short gameIdentifier, short marketplaceIdentifier, CancellationToken cancellationToken);
}
