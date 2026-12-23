namespace VirtualEconomyIndex.Web.Components.RouteMap;

/// <summary>One market on the map.</summary>
/// <param name="Name">The name of the place.</param>
/// <param name="X">The place on the map from the left, in units of the drawing.</param>
/// <param name="Y">The place on the map from the top, in units of the drawing.</param>
/// <param name="Ask">The lowest price of a seller.</param>
/// <param name="Bid">What a seller gets before tax, or null when nobody is buying.</param>
/// <param name="AskText">The lowest price as printed.</param>
/// <param name="AgeText">How long ago a player saw the price, where players report it.</param>
/// <param name="IsFaint">True when that is long ago.</param>
public sealed record RouteMapHub(string Name, int X, int Y, decimal Ask, decimal? Bid, string AskText, string? AgeText = null, bool IsFaint = false);
