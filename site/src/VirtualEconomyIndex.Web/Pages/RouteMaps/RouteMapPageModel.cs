using VirtualEconomyIndex.Web.Components.RouteMap;

namespace VirtualEconomyIndex.Web.Pages.RouteMaps;

/// <summary>The best trip of a game on its map, and the next ones as a list.</summary>
public sealed record RouteMapPageModel(RouteMapContent Map, string MoreHeading, string MoreNote, IReadOnlyList<RouteTrip> More, bool OpensPage = false);
