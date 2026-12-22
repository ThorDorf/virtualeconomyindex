using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>Texts a game may word its own way: the key with the slug or the short name of the game after it (<c>most-traded.Heading.gw2</c>), else the shared key.</summary>
public static class GameText
{
    public static string ForGame(this IStringLocalizer text, string key, string gameName, params object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(text);

        var ofGame = text[key + "." + gameName, arguments];
        return ofGame.ResourceNotFound ? text[key, arguments].Value : ofGame.Value;
    }
}
