using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData;

/// <summary>
/// The items whose prices are read. The source has identifiers only, so names and categories come with the site, in
/// <c>AlbionOnlineItems.json</c>; the README of this folder says how to renew it after an update of the game.
/// </summary>
public sealed class AlbionOnlineItemList
{
    private const string ResourceName = "VirtualEconomyIndex.Ingestion.Connectors.AlbionOnlineData.AlbionOnlineItems.json";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    public IReadOnlyList<AlbionOnlineItem> Items { get; init; } = Read();

    private static List<AlbionOnlineItem> Read()
    {
        using Stream stream = typeof(AlbionOnlineItemList).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is missing.");
        return JsonSerializer.Deserialize<List<AlbionOnlineItem>>(stream, SerializerOptions)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is empty.");
    }
}
