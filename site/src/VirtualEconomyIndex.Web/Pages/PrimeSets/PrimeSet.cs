namespace VirtualEconomyIndex.Web.Pages.PrimeSets;

/// <summary>What the set of one prime Warframe cost round the day it was vaulted. All prices are platinum, the middle price of closed trades.</summary>
/// <param name="Name">Such as "Wisp Prime".</param>
/// <param name="Slug">The address of its item page, such as <c>wisp-prime-set</c>.</param>
/// <param name="Picture">Its picture on warframe.market, without the start of the address.</param>
/// <param name="Vaulted">The day its relics stopped dropping.</param>
/// <param name="AtVaulting">The middle of the seven daily prices round that day.</param>
/// <param name="AfterThreeMonths">The same three months later, or null when that day has not come.</param>
/// <param name="AfterYear">The same a year later, or null.</param>
/// <param name="Weeks">A price for every week from <see cref="WeeksBefore"/> weeks before to <see cref="WeeksAfter"/> weeks after that day; null where there is none.</param>
public sealed record PrimeSet(
    string Name,
    string Slug,
    string Picture,
    DateOnly Vaulted,
    decimal AtVaulting,
    decimal? AfterThreeMonths,
    decimal? AfterYear,
    IReadOnlyList<decimal?> Weeks)
{
    public const int WeeksBefore = 13;

    public const int WeeksAfter = 52;

    /// <summary>The week of <see cref="AfterThreeMonths"/>, counted from the vaulting.</summary>
    public const int ThreeMonthsWeek = 13;
}

/// <summary>A set that came back for good: its price in the week before and two weeks later.</summary>
public sealed record ReturnedPrimeSet(string Name, string Slug, string Picture, decimal Before, decimal After);

/// <summary>A set that comes back for a few weeks.</summary>
public sealed record ReturningPrimeSet(string Name, string Slug, string Picture);
