namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardDetails;

/// <summary>The slugs of the card games whose item pages carry the sections of this folder.</summary>
internal static class TradingCardGames
{
    public const string Pokemon = "pokemon";
    public const string YuGiOh = "yu-gi-oh";

    public static bool Contains(string gameSlug) => gameSlug is Pokemon or YuGiOh;
}
