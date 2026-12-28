namespace VirtualEconomyIndex.Web.Pages.Items.PriceGuess;

/// <summary>The addresses that answer a guess on the page of an item. They start with <c>/play/</c>, the only place <c>daily-game.js</c> asks.</summary>
public static class PriceGuessPaths
{
    public const string Route = "/play/price-guess/{gameSlug}/{itemSlug}/";

    /// <summary>Where the answers of a game start.</summary>
    public static string OfGame(string gameSlug) => "/play/price-guess/" + gameSlug + "/";

    /// <summary>The address for one item.</summary>
    public static string Of(string gameSlug, string itemSlug) => OfGame(gameSlug) + itemSlug + "/";
}
