#pragma warning disable IDE0130
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Domain.Catalogue;

public static class GameAttributeSerializer
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    public static string Serialize<T>(T attributes) => JsonSerializer.Serialize(attributes, Options);

    public static T? Deserialize<T>(string? json) =>
        string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json, Options);

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
