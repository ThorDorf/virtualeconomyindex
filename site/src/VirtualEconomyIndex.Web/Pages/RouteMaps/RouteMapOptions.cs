using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Pages.RouteMaps;

/// <summary>The maps of the markets inside a game. Section <c>RouteMaps</c>.</summary>
public sealed class RouteMapOptions
{
    public const string SectionName = "RouteMaps";

    /// <summary>The maps by the slug of the game. The texts are the keys of <see cref="RouteMapBuilder"/> that end in the slug.</summary>
    public IReadOnlyDictionary<string, RouteMapGameOptions> Games { get; set; } = new Dictionary<string, RouteMapGameOptions>(StringComparer.Ordinal);

    /// <summary>The trips below the best one on the page of the game.</summary>
    [Range(0, 24)]
    public int MoreTripCount { get; set; } = 6;
}
