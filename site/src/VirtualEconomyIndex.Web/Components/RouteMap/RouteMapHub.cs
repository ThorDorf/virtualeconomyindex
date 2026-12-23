namespace VirtualEconomyIndex.Web.Components.RouteMap;

/// <summary>One market on the map.</summary>
/// <param name="Name">The name of the place.</param>
/// <param name="X">The place on the map from the left, in units of the drawing.</param>
/// <param name="Y">The place on the map from the top, in units of the drawing.</param>
/// <param name="Ask">The lowest price of a seller.</param>
/// <param name="Bid">The highest price of a buyer, or null when nobody is buying.</param>
/// <param name="AskText">The lowest price as printed.</param>
public sealed record RouteMapHub(string Name, int X, int Y, decimal Ask, decimal? Bid, string AskText);
