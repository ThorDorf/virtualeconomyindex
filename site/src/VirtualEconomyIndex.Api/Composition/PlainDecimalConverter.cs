using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Api.Composition;

/// <summary>Writes 31.6500, as the database holds it, as 31.65.</summary>
internal sealed class PlainDecimalConverter : JsonConverter<decimal>
{
    private const string Format = "0.############################";

    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.GetDecimal();

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteRawValue(value.ToString(Format, CultureInfo.InvariantCulture));
    }
}
