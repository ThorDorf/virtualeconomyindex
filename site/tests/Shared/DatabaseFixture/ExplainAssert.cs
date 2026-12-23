using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;
using Xunit.Sdk;

namespace VirtualEconomyIndex.Testing;

/// <summary>Asserts on the MySQL plan of a statement (data model section 7).</summary>
public static class ExplainAssert
{
    /// <summary>
    /// Runs <c>EXPLAIN</c> for <paramref name="sql"/> and passes when the plan row of <paramref name="tableName"/>
    /// names <paramref name="indexName"/> in <c>key</c> or <c>possible_keys</c> (<c>PRIMARY</c> for the primary key).
    /// Otherwise throws <see cref="XunitException"/> with the whole plan.
    /// </summary>
    public static async Task CanUseIndexAsync(VirtualEconomyIndexDbContext context, string sql, string tableName, string indexName)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);
        ArgumentException.ThrowIfNullOrWhiteSpace(tableName);
        ArgumentException.ThrowIfNullOrWhiteSpace(indexName);

        var connection = context.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
        {
            await connection.OpenAsync();
        }

        try
        {
            await using var command = connection.CreateCommand();
#pragma warning disable CA2100 // The statement is written by the test that calls this method.
            command.CommandText = "EXPLAIN " + sql;
#pragma warning restore CA2100
            await using var reader = await command.ExecuteReaderAsync();
            var plan = new StringBuilder();
            var matched = false;
            while (await reader.ReadAsync())
            {
                var rowTable = ReadText(reader, "table");
                var key = ReadText(reader, "key");
                var possibleKeys = ReadText(reader, "possible_keys");
                plan.AppendLine(CultureInfo.InvariantCulture, $"table={rowTable} type={ReadText(reader, "type")} possible_keys={possibleKeys} key={key} rows={ReadText(reader, "rows")} Extra={ReadText(reader, "Extra")}");

                if (string.Equals(rowTable, tableName, StringComparison.Ordinal)
                    && (ContainsIndex(key, indexName) || ContainsIndex(possibleKeys, indexName)))
                {
                    matched = true;
                }
            }

            if (!matched)
            {
                throw new XunitException($"The plan does not use index '{indexName}' of table '{tableName}'. Statement: {sql}{Environment.NewLine}Plan:{Environment.NewLine}{plan}");
            }
        }
        finally
        {
            if (openedHere)
            {
                await connection.CloseAsync();
            }
        }
    }

    /// <summary>Throws when MySQL would run a part of <paramref name="sql"/> once for each row of another part.</summary>
    public static async Task HasNoDependentSubqueryAsync(VirtualEconomyIndexDbContext context, string sql)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(sql);

        var plan = new List<string>();
        await context.Database.OpenConnectionAsync();
        try
        {
            await using var command = context.Database.GetDbConnection().CreateCommand();
#pragma warning disable CA2100 // The statement is written by the test that calls this method.
            command.CommandText = "EXPLAIN " + sql;
#pragma warning restore CA2100
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                plan.Add(ReadText(reader, "select_type") + " " + ReadText(reader, "table"));
            }
        }
        finally
        {
            await context.Database.CloseConnectionAsync();
        }

        if (plan.Any(row => row.StartsWith("DEPENDENT", StringComparison.Ordinal)))
        {
            throw new XunitException($"The plan runs a subquery for every row. Statement: {sql}{Environment.NewLine}Plan: {string.Join(", ", plan)}");
        }
    }

    private static bool ContainsIndex(string list, string indexName)
    {
        return list.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Contains(indexName, StringComparer.Ordinal);
    }

    private static string ReadText(DbDataReader reader, string columnName)
    {
        var ordinal = reader.GetOrdinal(columnName);
        return reader.IsDBNull(ordinal) ? string.Empty : Convert.ToString(reader.GetValue(ordinal), CultureInfo.InvariantCulture) ?? string.Empty;
    }
}
