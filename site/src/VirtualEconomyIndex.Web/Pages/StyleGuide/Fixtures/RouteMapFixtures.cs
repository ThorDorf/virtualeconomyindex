using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.RouteMap;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Sample data for the RouteMap example.</summary>
public static class RouteMapFixtures
{
    private static readonly RouteMapHub North = new("Jita", 317, 50, 3.92m, 3.66m, "3.92 ISK");
    private static readonly RouteMapHub West = new("Dodixie", 107, 373, 3.17m, 2.84m, "3.17 ISK");
    private static readonly RouteMapHub East = new("Rens", 425, 483, 3.40m, null, "3.40 ISK");

    public static RouteMapContent Trip { get; } = new(
        "eve",
        "The best trip",
        "Buy in Dodixie for 3.17 ISK, sell in Jita for 3.66 ISK. 15 jumps on the safe route.",
        [North, West, East],
        650,
        540,
        7.5m,
        new Dictionary<string, int>(StringComparer.Ordinal) { ["Dodixie|Jita"] = 15, ["Dodixie|Rens"] = 14, ["Jita|Rens"] = 25 },
        " ISK",
        ItemName: "Tritanium",
        ItemUrl: "#",
        From: West,
        To: North,
        ProfitText: "0.22 ISK");

    public static RouteMapContent Opening { get; } = Trip with
    {
        PageHeading = "EVE Online item prices",
        PageLead = "20,223 items, priced every day.",
        Trail = [new BreadcrumbItem("Home", "/"), new BreadcrumbItem("EVE Online", null)],
    };

    public static RouteMapContent NoTrip { get; } = Trip with { Heading = "No trip pays", Lead = "Dodixie is cheapest, at 3.17 ISK.", From = null, To = null, ProfitText = null, ItemName = null, ItemUrl = null };
}
