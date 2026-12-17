namespace VirtualEconomyIndex.Data.Composition.Hosting;

/// <summary>
/// Logging scope keys that <see cref="ApplicationLogLoggerProvider"/> copies into the columns of the same name of
/// <c>application_log</c> (architecture section 9.7). Begin a scope with a key-value pair of one of these names, for example
/// <c>logger.BeginScope(new Dictionary&lt;string, object?&gt; { [ApplicationLogScopeNames.JobName] = "ReferencePriceJob" })</c>.
/// The innermost scope wins.
/// </summary>
public static class ApplicationLogScopeNames
{
    public const string JobName = "job_name";

    public const string JobRunIdentifier = "job_run_identifier";

    public const string ConnectorName = "connector_name";
}
