namespace VirtualEconomyIndex.Web.Pages.Games.Hub;

/// <summary>The fixed paths below a game (decisions section 5). A category path always comes from a read model.</summary>
public static class GameHubPaths
{
    public static string Hub(string gameSlug) => $"/{gameSlug}/";

    public static string Category(string gameSlug, string categoryPath) => $"/{gameSlug}/{categoryPath}/";

    public static string Cases(string gameSlug) => $"/{gameSlug}/cases/";

    public static string Collections(string gameSlug) => $"/{gameSlug}/collections/";

    public static string AllItems(string gameSlug) => $"/{gameSlug}/all-items/";
}
