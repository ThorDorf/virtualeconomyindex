namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>
/// A table of the job runner (<c>job_runs</c> or <c>job_state</c>) does not exist. Their migrations belong to workstream
/// DAT; until they exist a <c>/jobs/run</c> call ends with this error, which names the table, instead of a generic one.
/// </summary>
public sealed class JobTableMissingException : Exception
{
    public JobTableMissingException()
        : this("A table of the job runner does not exist.")
    {
    }

    public JobTableMissingException(string message)
        : base(message)
    {
    }

    public JobTableMissingException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>The missing table.</summary>
    public string TableName { get; init; } = string.Empty;

    /// <summary>Creates the exception for <paramref name="tableName"/>, with a message that names it.</summary>
    public static JobTableMissingException ForTable(string tableName, Exception? innerException)
    {
        var message = $"The table {tableName} does not exist. It is created by a migration of workstream DAT; apply the migrations and call again.";
        return innerException is null
            ? new JobTableMissingException(message) { TableName = tableName }
            : new JobTableMissingException(message, innerException) { TableName = tableName };
    }
}
