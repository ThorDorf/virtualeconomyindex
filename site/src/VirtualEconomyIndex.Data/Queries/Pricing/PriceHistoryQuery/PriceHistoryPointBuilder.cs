#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>Turns stored rows into one point per bucket, carrying the previous close over buckets without a row.</summary>
internal static class PriceHistoryPointBuilder
{
    /// <summary>
    /// A bucket without a row repeats the previous close with <c>IsCarriedForward</c> true; buckets before the first known
    /// value are left out. A row without a close (a delisting) ends the known value: the bucket is left out, and so are the
    /// following buckets without a row, until a row with a close appears.
    /// </summary>
    public static List<PriceHistoryPointReadModel> Build(
        DateTime firstBucketUtc,
        DateTime lastBucketUtc,
        PriceHistoryGranularity granularity,
        IReadOnlyList<PriceHistorySourceRow> rows,
        PriceHistorySourceRow? previousRow)
    {
        var rowsByStart = new Dictionary<DateTime, PriceHistorySourceRow>(rows.Count);
        foreach (PriceHistorySourceRow row in rows)
        {
            rowsByStart[row.PeriodStartUtc] = row;
        }

        decimal? knownClose = previousRow?.Close;
        int? knownQuantity = previousRow?.Quantity;
        var points = new List<PriceHistoryPointReadModel>();

        for (DateTime bucket = firstBucketUtc; bucket <= lastBucketUtc; bucket = Next(bucket, granularity))
        {
            if (rowsByStart.TryGetValue(bucket, out PriceHistorySourceRow? row))
            {
                if (row.Close is not { } close)
                {
                    knownClose = null;
                    knownQuantity = null;
                    continue;
                }

                points.Add(new PriceHistoryPointReadModel(
                    bucket,
                    row.Open ?? close,
                    row.High ?? close,
                    row.Low ?? close,
                    close,
                    row.Quantity,
                    false,
                    row.IsImported));
                knownClose = close;
                knownQuantity = row.Quantity;
            }
            else if (knownClose is { } carried)
            {
                points.Add(new PriceHistoryPointReadModel(bucket, carried, carried, carried, carried, knownQuantity, true));
            }
        }

        return points;
    }

    public static DateTime Next(DateTime bucketUtc, PriceHistoryGranularity granularity) =>
        granularity == PriceHistoryGranularity.Daily ? bucketUtc.AddDays(1) : bucketUtc.AddHours(1);

    /// <summary>The start of the hour or day (Coordinated Universal Time) that contains the moment.</summary>
    public static DateTime BucketStart(DateTime momentUtc, PriceHistoryGranularity granularity)
    {
        DateTime utc = AsUtc(momentUtc);
        DateTime start = granularity == PriceHistoryGranularity.Daily
            ? utc.Date
            : new DateTime(utc.Year, utc.Month, utc.Day, utc.Hour, 0, 0);
        return DateTime.SpecifyKind(start, DateTimeKind.Utc);
    }

    /// <summary>A local time is converted; an unspecified time is taken as Coordinated Universal Time.</summary>
    public static DateTime AsUtc(DateTime moment) => moment.Kind == DateTimeKind.Local ? moment.ToUniversalTime() : moment;
}
