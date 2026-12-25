namespace VirtualEconomyIndex.Web.Pages.LeftTheArmory;

/// <summary>One item that left the Armory, with its price then and since, in United States dollars.</summary>
/// <param name="Slug">Its name in the address of its item page.</param>
/// <param name="Name">Its name, without "Sticker" in front.</param>
/// <param name="Wear">The wear the prices are for; null where the item has none.</param>
/// <param name="Picture">The picture key.</param>
/// <param name="Leaving">What it sold for in the week before it left.</param>
/// <param name="After30Days">Thirty days later; null when that day has not come or too few were sold.</param>
/// <param name="After90Days">Ninety days later, or null.</param>
/// <param name="Now">What it sold for in the last week counted.</param>
/// <param name="FirstWeek">The last day of the first week of <paramref name="Weeks"/>.</param>
/// <param name="Weeks">One price a week, from three months before it left to the last day.</param>
public sealed record ArmoryItem(
    string Slug,
    string Name,
    string? Wear,
    string Picture,
    decimal Leaving,
    decimal? After30Days,
    decimal? After90Days,
    decimal Now,
    DateOnly FirstWeek,
    IReadOnlyList<decimal> Weeks)
{
    public decimal ChangePercent => ((Now / Leaving) - 1) * 100;

    public bool CostsLess => Now < Leaving;
}

/// <summary>The items that left on one day, the one that did best since first.</summary>
/// <param name="Day">The day they left.</param>
/// <param name="IsCertain">False where neither Valve nor a report of that day names the day.</param>
/// <param name="Groups">The collections, sticker packs and single items they belong to.</param>
/// <param name="MiddleChange">The change in percent of the middle one of them since that day.</param>
/// <param name="StayedChange">The same for the skins of the Overpass 2024 Collection, which was in the Armory all the time.</param>
/// <param name="Items">The items.</param>
public sealed record ArmoryDeparture(DateOnly Day, bool IsCertain, IReadOnlyList<string> Groups, int MiddleChange, int StayedChange, IReadOnlyList<ArmoryItem> Items);

/// <summary>Everything that left the Armory until the last day counted.</summary>
public sealed record ArmoryDepartures(DateOnly LastDay, IReadOnlyList<ArmoryDeparture> Departures);
