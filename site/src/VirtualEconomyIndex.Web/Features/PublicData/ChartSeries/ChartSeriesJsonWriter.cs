using System.Globalization;
using System.Text.Json;

namespace VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;

/// <summary>
/// Writes <c>{ "series": [ { "name", "slot", "points": [ { "time": "2026-12-16", "value": 31.2 } ] } ] }</c>, the shape
/// <c>price-chart.js</c> expects (DES-051): points oldest first, <c>time</c> the date, values as plain numbers.
/// </summary>
public static class ChartSeriesJsonWriter
{
    private const string DateFormat = "yyyy-MM-dd";

    public static byte[] Write(IReadOnlyList<ChartSeriesLine> series)
    {
        ArgumentNullException.ThrowIfNull(series);

        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream))
        {
            writer.WriteStartObject();
            writer.WriteStartArray("series");
            foreach (var line in series)
            {
                writer.WriteStartObject();
                writer.WriteString("name", line.Name);
                writer.WriteNumber("slot", line.Slot);
                writer.WriteStartArray("points");
                foreach (var point in line.Points.OrderBy(point => point.Time))
                {
                    writer.WriteStartObject();
                    writer.WriteString("time", point.Time.ToString(DateFormat, CultureInfo.InvariantCulture));
                    writer.WriteNumber("value", point.Value);
                    writer.WriteEndObject();
                }

                writer.WriteEndArray();
                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        return stream.ToArray();
    }
}
