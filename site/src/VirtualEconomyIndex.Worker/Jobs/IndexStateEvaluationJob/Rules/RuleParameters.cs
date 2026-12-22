using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Rules;

/// <summary>Adds only the batch parameters, for rules that need no other value.</summary>
internal static class BatchParameters
{
    public static Action<MySqlCommand> For(int afterEntityIdentifier, int batchSize) => command =>
    {
        command.Parameters.AddWithValue("@afterEntityIdentifier", afterEntityIdentifier);
        command.Parameters.AddWithValue("@batchSize", batchSize);
    };
}

/// <summary>The parameter values of <see cref="DataQualitySql"/> for one evaluation.</summary>
internal sealed record RuleParameters(DateTime NowUtc, DateOnly Today, DateTime CurrentSinceUtc, DateOnly HistoryWindowStart, int MinimumHistoryDays, DateTime ReleaseSinceUtc, int AfterEntityIdentifier, int BatchSize)
{
    public static RuleParameters Create(
        DateTime nowUtc,
        IndexStateEvaluationSharedThresholds thresholds,
        IndexStateEvaluationJobOptions options,
        int minimumHistoryDays,
        int afterEntityIdentifier,
        int batchSize)
    {
        ArgumentNullException.ThrowIfNull(thresholds);
        ArgumentNullException.ThrowIfNull(options);
        var today = DateOnly.FromDateTime(nowUtc);
        return new RuleParameters(
            nowUtc,
            today,
            nowUtc.AddMinutes(-thresholds.StaleAfterMinutes),
            DataQualityCriteria.HistoryWindowStart(today, minimumHistoryDays, options.MaximumHistoryGapDays),
            minimumHistoryDays,
            nowUtc.AddDays(-options.ReleaseHistoryExceptionDays),
            afterEntityIdentifier,
            batchSize);
    }

    public void AddTo(MySqlCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        command.Parameters.AddWithValue("@nowUtc", NowUtc);
        command.Parameters.AddWithValue("@today", Today.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@currentSinceUtc", CurrentSinceUtc);
        command.Parameters.AddWithValue("@historyWindowStart", HistoryWindowStart.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@minimumHistoryDays", MinimumHistoryDays);
        command.Parameters.AddWithValue("@releaseSinceUtc", ReleaseSinceUtc);
        command.Parameters.AddWithValue("@historyWindowEnd", Today.AddDays(-1).ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@afterEntityIdentifier", AfterEntityIdentifier);
        command.Parameters.AddWithValue("@batchSize", BatchSize);
    }
}

/// <summary>Runs one read statement of a rule.</summary>
internal static class RuleReader
{
    public static async Task<List<TRow>> ReadAsync<TRow>(
        MySqlDataSource dataSource,
        string statement,
        Action<MySqlCommand> addParameters,
        Func<MySqlDataReader, TRow> map,
        CancellationToken cancellationToken)
    {
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // Constant statements of the rules; every value is a parameter.
        command.CommandText = statement;
#pragma warning restore CA2100
        addParameters(command);
        var rows = new List<TRow>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            rows.Add(map(reader));
        }

        return rows;
    }

    public static DateOnly? ReadDate(MySqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? null : DateOnly.FromDateTime(reader.GetDateTime(ordinal));

    public static int ReadInt(MySqlDataReader reader, int ordinal) =>
        reader.IsDBNull(ordinal) ? 0 : Convert.ToInt32(reader.GetValue(ordinal), System.Globalization.CultureInfo.InvariantCulture);

    public static bool ReadBoolean(MySqlDataReader reader, int ordinal) => ReadInt(reader, ordinal) != 0;
}
