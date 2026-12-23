using System.Text.Json.Serialization;

namespace VirtualEconomyIndex.Worker.Distribution.Channels.Bluesky;

/// <summary>One clickable part of a text (<c>app.bsky.richtext.facet</c>).</summary>
internal sealed record BlueskyFacet(
    [property: JsonPropertyName("index")] BlueskyByteSlice Index,
    [property: JsonPropertyName("features")] IReadOnlyList<BlueskyFacetFeature> Features);

internal sealed record BlueskyByteSlice(
    [property: JsonPropertyName("byteStart")] int ByteStart,
    [property: JsonPropertyName("byteEnd")] int ByteEnd);

internal sealed record BlueskyFacetFeature(
    [property: JsonPropertyName("$type")] string Type,
    [property: JsonPropertyName("uri"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Uri = null,
    [property: JsonPropertyName("tag"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Tag = null);
