using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Scheduling.Running;

/// <summary>Column lengths and value conversions shared by the two stores of the job runner.</summary>
internal static class JobDatabaseText
{
    /// <summary>Longest value of a <c>VARCHAR(100)</c> column (<c>job_name</c>, <c>host_name</c>).</summary>
    public const int NameMaximumLength = 100;

    /// <summary>Longest value of a <c>VARCHAR(1000)</c> column (<c>summary</c>, <c>last_summary</c>).</summary>
    public const int SummaryMaximumLength = 1000;

    /// <summary>Longest value written to a <c>TEXT</c> column: 65,535 bytes and up to 4 bytes per <c>utf8mb4</c> character.</summary>
    public const int LongTextMaximumLength = 16_000;

    public static string? Truncate(string? value, int maximumLength)
    {
        return value is null || value.Length <= maximumLength ? value : value[..maximumLength];
    }

    public static object ValueOrNull(object? value)
    {
        return value ?? DBNull.Value;
    }

    public static DateTime? ReadUtc(MySqlDataReader reader, int ordinal)
    {
        return reader.IsDBNull(ordinal) ? null : DateTime.SpecifyKind(reader.GetDateTime(ordinal), DateTimeKind.Utc);
    }

    /// <summary>True when <paramref name="exception"/> is MySQL error 1146, a table that does not exist.</summary>
    public static bool IsMissingTable(MySqlException exception)
    {
        return exception.ErrorCode == MySqlErrorCode.NoSuchTable;
    }
}
