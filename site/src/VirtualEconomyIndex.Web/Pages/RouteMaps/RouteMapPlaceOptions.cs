namespace VirtualEconomyIndex.Web.Pages.RouteMaps;

/// <summary>A place on the map, and the jumps from there to other places by the name of their connector.</summary>
public sealed class RouteMapPlaceOptions
{
    public int X { get; set; }

    public int Y { get; set; }

    /// <summary>The jumps on the safe route. Every pair of places stands once, at either end.</summary>
    public IReadOnlyDictionary<string, int> Jumps { get; set; } = new Dictionary<string, int>(StringComparer.Ordinal);
}
