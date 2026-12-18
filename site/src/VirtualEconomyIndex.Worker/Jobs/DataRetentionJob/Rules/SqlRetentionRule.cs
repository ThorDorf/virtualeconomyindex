using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.DataRetentionJob.Rules;

/// <summary>
/// A rule that deletes with one parameterised <c>DELETE ... LIMIT @batchSize</c> statement in its own short transaction. The
/// statement is a constant of the derived class and never built from input.
/// </summary>
public abstract class SqlRetentionRule(MySqlDataSource dataSource) : IRetentionRule
{
    public abstract string TableName { get; }

    /// <summary>The statement; it uses <c>@batchSize</c> and the parameters added by <see cref="AddParameters"/>.</summary>
    protected abstract string Statement { get; }

    /// <summary>Adds the parameters of <see cref="Statement"/> other than <c>@batchSize</c>.</summary>
    protected abstract void AddParameters(MySqlParameterCollection parameters, DateTime nowUtc);

    public async Task<int> DeleteBatchAsync(DateTime nowUtc, int batchSize, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(batchSize);

        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
#pragma warning disable CA2100 // The statement is a constant of the derived class, never input.
        await using var command = new MySqlCommand(Statement, connection, transaction);
#pragma warning restore CA2100
        command.Parameters.AddWithValue("@batchSize", batchSize);
        AddParameters(command.Parameters, nowUtc);
        var deletedCount = await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return deletedCount;
    }

    /// <summary>Adds <c>@cutoff</c>: <paramref name="nowUtc"/> minus <paramref name="days"/> days.</summary>
    protected static void AddCutoff(MySqlParameterCollection parameters, DateTime nowUtc, int days)
    {
        parameters.AddWithValue("@cutoff", nowUtc.AddDays(-days));
    }
}
