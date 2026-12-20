namespace VirtualEconomyIndex.Worker.Jobs.DataQualityMonitorJob;

/// <summary>One data-quality check (task ING-048). A check only reads; it returns what it found and never writes.</summary>
public interface IDataQualityCheck
{
    string CheckName { get; }

    Task<IReadOnlyList<DataQualityFinding>> RunAsync(DateTime nowUtc, CancellationToken cancellationToken);
}
