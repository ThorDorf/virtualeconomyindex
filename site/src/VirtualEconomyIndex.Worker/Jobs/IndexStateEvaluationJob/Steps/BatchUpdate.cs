using System.Globalization;
using System.Text;
using MySqlConnector;

namespace VirtualEconomyIndex.Worker.Jobs.IndexStateEvaluationJob.Steps;

/// <summary>
/// Writes per-row values into <c>page_index_states</c> by primary key with one <c>UPDATE … JOIN (VALUES ROW(…), …)</c> per batch
/// (at most <c>IndexationGate:WriteBatchSize</c> rows, TECH-3). Every value is a parameter.
/// </summary>
internal static class BatchUpdate
{
    /// <summary>
    /// Runs <paramref name="setClause"/> for the rows in batches. <paramref name="columns"/> names the incoming columns after
    /// <c>identifier</c>; <paramref name="values"/> gives, per row, the identifier followed by one value per column.
    /// </summary>
    public static async Task<int> ExecuteAsync(
        MySqlConnection connection,
        IReadOnlyList<string> columns,
        string setClause,
        IReadOnlyList<object?[]> values,
        int batchSize,
        Action<MySqlCommand>? addSharedParameters,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(columns);
        ArgumentNullException.ThrowIfNull(values);

        var changed = 0;
        for (var start = 0; start < values.Count; start += batchSize)
        {
            var count = Math.Min(batchSize, values.Count - start);
            await using var command = connection.CreateCommand();
            var text = new StringBuilder("UPDATE page_index_states AS page JOIN (VALUES ");
            for (var row = 0; row < count; row++)
            {
                var rowValues = values[start + row];
                text.Append(row == 0 ? "ROW(" : ", ROW(");
                for (var column = 0; column < rowValues.Length; column++)
                {
                    var name = string.Create(CultureInfo.InvariantCulture, $"@value{row}x{column}");
                    text.Append(column == 0 ? name : ", " + name);
                    command.Parameters.AddWithValue(name, rowValues[column] ?? DBNull.Value);
                }

                text.Append(')');
            }

            text.Append(") AS incoming (identifier, ").Append(string.Join(", ", columns)).Append(") ON page.identifier = incoming.identifier SET ").Append(setClause);
#pragma warning disable CA2100 // Built from fixed column names and parameter names; every value is a parameter.
            command.CommandText = text.ToString();
#pragma warning restore CA2100
            addSharedParameters?.Invoke(command);
            changed += await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        return changed;
    }
}
