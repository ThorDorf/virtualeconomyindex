using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Components.RouteMap;

/// <summary>What a route map shows.</summary>
/// <param name="GameSlug">The game, whose own words the texts of the map are.</param>
/// <param name="Heading">The heading, which says whether a trip pays.</param>
/// <param name="Lead">The trip in one or two sentences.</param>
/// <param name="Hubs">The markets with a price.</param>
/// <param name="Width">The width of the drawing.</param>
/// <param name="Height">The height of the drawing.</param>
/// <param name="SaleTaxPercent">What the game takes from the seller, for the trips the visitor chooses.</param>
/// <param name="Jumps">The length of the trips by the names of both ends in alphabetical order, joined by a bar.</param>
/// <param name="CurrencyText">The currency after a number, such as " ISK".</param>
/// <param name="ItemName">The item the trip is made with, where the page itself is not about it.</param>
/// <param name="ItemUrl">The page of that item.</param>
/// <param name="From">The hub to buy in when a trip pays.</param>
/// <param name="To">The hub to sell in when a trip pays.</param>
/// <param name="ProfitText">What is left of the trip as printed.</param>
/// <param name="FractionDigits">The digits after the point in the numbers the script writes.</param>
/// <param name="EmptyPlaces">The places without a price, drawn faintly so that the map keeps its shape.</param>
public sealed record RouteMapContent(
    string GameSlug,
    string Heading,
    string Lead,
    IReadOnlyList<RouteMapHub> Hubs,
    int Width,
    int Height,
    decimal SaleTaxPercent,
    IReadOnlyDictionary<string, int> Jumps,
    string CurrencyText,
    string? ItemName = null,
    string? ItemUrl = null,
    RouteMapHub? From = null,
    RouteMapHub? To = null,
    string? ProfitText = null,
    int FractionDigits = 2,
    IReadOnlyList<RouteMapEmptyPlace>? EmptyPlaces = null)
{
    /// <summary>The name of the page when the map opens it; the map then prints the level-one heading and the breadcrumb.</summary>
    public string? PageHeading { get; init; }

    /// <summary>One sentence below <see cref="PageHeading"/>.</summary>
    public string? PageLead { get; init; }

    public IReadOnlyList<BreadcrumbItem> Trail { get; init; } = [];
}
