using System.Text.Json;

namespace VirtualEconomyIndex.Web.Pages.LeftTheArmory;

/// <summary>Reads the counted prices once; <c>infrastructure/left_the_armory.py</c> writes them.</summary>
public sealed class ArmoryDepartureList
{
    private const string ResourceName = "VirtualEconomyIndex.Web.Pages.LeftTheArmory.left-the-armory.json";

    private static readonly JsonSerializerOptions Format = new(JsonSerializerDefaults.Web);

    public ArmoryDepartureList()
    {
        using var stream = typeof(ArmoryDepartureList).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is missing.");
        var counted = JsonSerializer.Deserialize<ArmoryDepartures>(stream, Format)
            ?? throw new InvalidOperationException($"The resource {ResourceName} is empty.");
        LastDay = counted.LastDay;
        Departures = [.. counted.Departures.OrderByDescending(departure => departure.Items.Count > 1).ThenBy(departure => departure.Day)];
        ItemCount = Departures.Sum(departure => departure.Items.Count);
        CheaperCount = Departures.Sum(departure => departure.Items.Count(item => item.CostsLess));
    }

    public DateOnly LastDay { get; }

    /// <summary>The days on which many items left first, then the single guns.</summary>
    public IReadOnlyList<ArmoryDeparture> Departures { get; }

    public int ItemCount { get; }

    public int CheaperCount { get; }

    public (ArmoryDeparture Departure, ArmoryItem Item)? Find(string? slug) => Departures
        .SelectMany(departure => departure.Items.Select(item => ((ArmoryDeparture, ArmoryItem)?)(departure, item)))
        .FirstOrDefault(pair => pair!.Value.Item2.Slug == slug);
}
