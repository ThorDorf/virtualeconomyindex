namespace VirtualEconomyIndex.Ingestion.Shared;

/// <summary>
/// Optional part of the connector contract (decision DATA-9, architecture section 5.1, "Snapshots prepared in steps"): a
/// complete-snapshot connector whose source is one large file that cannot be downloaded and read inside one
/// <c>/jobs/run</c> step (decision TECH-4) prepares its snapshot over several steps. The connector must also have
/// <see cref="ConnectorCapabilities.ReturnsCompleteSnapshot"/> true.
/// </summary>
/// <remarks>
/// <para>Rules for <see cref="PrepareSnapshotAsync"/>:</para>
/// <list type="bullet">
/// <item><description>It does a bounded part of the preparation and returns before <c>deadlineUtc</c>. It downloads the
/// source into its own folder (<see cref="IConnectorDataDirectory.GetDirectory"/>), resuming a partial download where the
/// source allows it, and reads it there into a compact staged file.</description></item>
/// <item><description>It returns <see cref="SnapshotPreparationStatus.InProgress"/> with the cursor to continue from, or
/// <see cref="SnapshotPreparationStatus.Ready"/> when the staged snapshot is complete, also when the source has not changed
/// since the last staged snapshot.</description></item>
/// <item><description>Every position the connector needs is kept in <see cref="SnapshotPreparation.ResumeCursor"/> (at most
/// <see cref="SnapshotPreparation.MaximumResumeCursorLength"/> characters, <c>connector_health.resume_cursor</c>). The
/// polling job passes the stored cursor in <see cref="ConnectorFetchContext.ResumeCursor"/>. The same cursor gives the same
/// result, because a recycle of the application can repeat any step (architecture section 4.1).</description></item>
/// <item><description>After <see cref="SnapshotPreparationStatus.Ready"/>,
/// <see cref="IMarketplaceConnector.FetchAsync"/> emits the whole staged snapshot from the local file, which is quick because
/// nothing is downloaded.</description></item>
/// <item><description>The connector never touches the database (connector procedure C6).</description></item>
/// </list>
/// </remarks>
public interface ISnapshotPreparingConnector : IMarketplaceConnector
{
    /// <summary>Does one bounded part of the preparation of the next complete snapshot and returns before <paramref name="deadlineUtc"/>.</summary>
    Task<SnapshotPreparation> PrepareSnapshotAsync(ConnectorFetchContext context, DateTime deadlineUtc, CancellationToken cancellationToken);
}
