namespace VirtualEconomyIndex.Web.Features.HostingProbe;

/// <summary>The label at the start of each line of the hosting probe, followed by <c>": "</c> and the value.</summary>
public static class HostingProbeLabels
{
    public const string Process = "Process";
    public const string HostingModel = "Hosting model";
    public const string WorkingSet = "Working set";
    public const string AppDataWritable = "App_Data writable";
    public const string MySqlServer = "MySQL server";
    public const string DatabaseSize = "Database size";
    public const string RoundTripMedian = "SELECT 1 round trip median";
    public const string BulkInsert = "INSERT ... ON DUPLICATE KEY UPDATE";
    public const string OutboundHttps = "Outbound HTTPS";
    public const string ClientAddress = "Client address";

    /// <summary>Every label, in the order of the lines (<see cref="OutboundHttps"/> appears once per address).</summary>
    public static readonly IReadOnlyList<string> All =
    [
        Process, HostingModel, WorkingSet, AppDataWritable, MySqlServer, DatabaseSize, RoundTripMedian, BulkInsert, OutboundHttps, ClientAddress,
    ];
}
