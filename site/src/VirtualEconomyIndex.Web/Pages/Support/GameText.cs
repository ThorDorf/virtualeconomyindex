using Microsoft.Extensions.Localization;

namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>Texts a game may word its own way: the key with the game's short name after it (<c>CheapestOn.Magic</c>), else the shared key.</summary>
public static class GameText
{
    public static string ForGame(this IStringLocalizer text, string key, string gameShortName, params object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(text);

        var ofGame = text[key + "." + gameShortName, arguments];
        return ofGame.ResourceNotFound ? text[key, arguments].Value : ofGame.Value;
    }
}
