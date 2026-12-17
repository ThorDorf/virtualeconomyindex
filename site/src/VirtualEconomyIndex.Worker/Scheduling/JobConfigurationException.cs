namespace VirtualEconomyIndex.Worker.Scheduling;

/// <summary>
/// The schedule of a job in <c>Jobs:&lt;Name&gt;</c> is missing or invalid. The message names the job and the
/// configuration key. A job with no valid schedule stops the application at start (architecture section 2.3).
/// </summary>
public sealed class JobConfigurationException : Exception
{
    public JobConfigurationException()
        : this("The schedule of a background job is missing or invalid.")
    {
    }

    public JobConfigurationException(string message)
        : base(message)
    {
        JobName = string.Empty;
        ConfigurationKey = string.Empty;
    }

    public JobConfigurationException(string message, Exception innerException)
        : base(message, innerException)
    {
        JobName = string.Empty;
        ConfigurationKey = string.Empty;
    }

    public JobConfigurationException(string jobName, string configurationKey, string problem)
        : base($"Job '{jobName}': configuration key '{configurationKey}' {problem}")
    {
        JobName = jobName;
        ConfigurationKey = configurationKey;
    }

    /// <summary>The job whose schedule is wrong.</summary>
    public string JobName { get; }

    /// <summary>The full configuration key that is missing or wrong, for example <c>Jobs:HourlyRollupJob:IntervalSeconds</c>.</summary>
    public string ConfigurationKey { get; }
}
