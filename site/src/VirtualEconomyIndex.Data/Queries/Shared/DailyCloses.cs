#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Data.Context;

namespace VirtualEconomyIndex.Data.Queries;

/// <summary>
/// The daily closes behind the graphs of many variants, in one statement by primary key. The database sends the closes of a
/// variant as one row: a list of 500 graphs is 500 rows instead of 15,000, and receiving rows is what takes the time.
/// </summary>
internal static class DailyCloses
{
    /// <summary>The closes from <paramref name="firstDate"/> to <paramref name="lastDate"/> of each variant, oldest first. Days without a price are left out.</summary>
    public static async Task<ILookup<int, SparklinePointReadModel>> ReadAsync(
        VirtualEconomyIndexDbContext context,
        IReadOnlyCollection<int> variantIdentifiers,
        DateOnly firstDate,
        DateOnly lastDate,
        CancellationToken cancellationToken)
    {
        if (variantIdentifiers.Count == 0)
        {
            return Array.Empty<SparklinePointReadModel>().ToLookup(_ => 0);
        }

        var identifiers = JsonSerializer.Serialize(variantIdentifiers);
        var first = firstDate.ToDateTime(TimeOnly.MinValue);
        var last = lastDate.ToDateTime(TimeOnly.MinValue);

        var rows = await context.Database
            .SqlQuery<DailyClosesRow>($"""
                SELECT daily.variant_identifier AS VariantIdentifier,
                    CAST(JSON_ARRAYAGG(JSON_ARRAY(DATEDIFF(daily.price_date, {first}), daily.close_price)) AS CHAR) AS Closes
                FROM (SELECT DISTINCT identifier FROM JSON_TABLE({identifiers}, '$[*]' COLUMNS (identifier INT PATH '$')) AS listed) AS requested
                STRAIGHT_JOIN reference_price_daily AS daily ON daily.variant_identifier = requested.identifier
                WHERE daily.price_date >= {first} AND daily.price_date <= {last} AND daily.close_price IS NOT NULL
                GROUP BY daily.variant_identifier
                """)
            .ToListAsync(cancellationToken);

        return rows
            .SelectMany(
                row => JsonSerializer.Deserialize<decimal[][]>(row.Closes)!.OrderBy(close => close[0]),
                (row, close) => (row.VariantIdentifier, Point: new SparklinePointReadModel(firstDate.AddDays((int)close[0]), close[1])))
            .ToLookup(entry => entry.VariantIdentifier, entry => entry.Point);
    }
}
