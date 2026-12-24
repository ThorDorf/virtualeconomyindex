namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

public static class MarketsPaths
{
    /// <summary>The address the page of each game stands in for, so that a change of game keeps the section.</summary>
    public const string Section = "/markets/";

    public static string Of(string gameSlug) => $"/{gameSlug}{Section}";
}
