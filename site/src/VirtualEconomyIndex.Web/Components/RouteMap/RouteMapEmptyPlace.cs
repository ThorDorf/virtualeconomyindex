namespace VirtualEconomyIndex.Web.Components.RouteMap;

/// <summary>A place of the map without a price for this item.</summary>
/// <param name="Name">The name of the place.</param>
/// <param name="X">The place on the map from the left, in units of the drawing.</param>
/// <param name="Y">The place on the map from the top, in units of the drawing.</param>
public sealed record RouteMapEmptyPlace(string Name, int X, int Y);
