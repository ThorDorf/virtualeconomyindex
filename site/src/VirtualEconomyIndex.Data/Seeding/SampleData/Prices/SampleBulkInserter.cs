using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using MySqlConnector;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// Writes entities with multi-row <c>INSERT</c> statements built from the model of the context (table, column names,
/// value conversions), so no statement runs once per row and no column name is repeated here. Every value is a number,
/// a date, a Boolean or an enumeration name produced by the sample generator; text is escaped by the connector.
/// Properties the database generates are left out.
/// </summary>
internal static class SampleBulkInserter
{
    public static async Task<int> InsertAsync<TEntity>(
        VirtualEconomyIndexDbContext context,
        MySqlConnection connection,
        MySqlTransaction transaction,
        IReadOnlyCollection<TEntity> rows,
        CancellationToken cancellationToken)
        where TEntity : class
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(connection);
        ArgumentNullException.ThrowIfNull(rows);

        if (rows.Count == 0)
        {
            return 0;
        }

        var entityType = context.Model.FindEntityType(typeof(TEntity))
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} is not part of the model.");
        var table = StoreObjectIdentifier.Create(entityType, StoreObjectType.Table)
            ?? throw new InvalidOperationException($"{typeof(TEntity).Name} is not mapped to a table.");
        var properties = entityType.GetProperties().Where(property => property.ValueGenerated == ValueGenerated.Never).ToList();
        var header = new StringBuilder()
            .Append("INSERT INTO `").Append(table.Name).Append("` (")
            .AppendJoin(", ", properties.Select(property => "`" + property.GetColumnName(table) + "`"))
            .Append(") VALUES ")
            .ToString();

        var inserted = 0;
        foreach (var chunk in rows.Chunk(PricesSampleSettings.RowsPerInsertStatement))
        {
            var text = new StringBuilder(header);
            var first = true;
            foreach (var row in chunk)
            {
                text.Append(first ? "(" : ", (");
                first = false;
                for (var position = 0; position < properties.Count; position++)
                {
                    if (position > 0)
                    {
                        text.Append(", ");
                    }

                    var property = properties[position];
                    var value = property.GetGetter().GetClrValue(row);
                    var converter = property.GetValueConverter();
                    AppendLiteral(text, converter is null ? value : converter.ConvertToProvider(value));
                }

                text.Append(')');
            }

#pragma warning disable CA2100 // Table and column names come from the model; every value is a formatted number, date or escaped text.
            await using var command = new MySqlCommand(text.ToString(), connection, transaction);
#pragma warning restore CA2100
            inserted += await command.ExecuteNonQueryAsync(cancellationToken);
        }

        return inserted;
    }

    private static void AppendLiteral(StringBuilder text, object? value)
    {
        switch (value)
        {
            case null:
                text.Append("NULL");
                break;
            case bool flag:
                text.Append(flag ? '1' : '0');
                break;
            case decimal number:
                text.Append(number.ToString(CultureInfo.InvariantCulture));
                break;
            case DateTime moment:
                text.Append('\'').Append(moment.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append('\'');
                break;
            case DateOnly day:
                text.Append('\'').Append(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)).Append('\'');
                break;
            case string content:
                text.Append('\'').Append(MySqlHelper.EscapeString(content)).Append('\'');
                break;
            case Enum enumeration:
                text.Append('\'').Append(enumeration.ToString()).Append('\'');
                break;
            case IFormattable number:
                text.Append(number.ToString(null, CultureInfo.InvariantCulture));
                break;
            default:
                throw new InvalidOperationException($"The sample data cannot write a value of type {value.GetType().Name}.");
        }
    }
}
