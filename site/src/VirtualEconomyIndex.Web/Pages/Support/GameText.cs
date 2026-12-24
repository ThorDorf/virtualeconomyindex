using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>
/// Texts a game may word its own way: the key with the slug or the short name of the game after it (<c>CheapestOn.Magic</c>), else the shared key. Sealed
/// products of a card game may be worded apart from its cards: <c>CheapestOn.Magic.Sealed</c>, else as the cards.
/// </summary>
public static class GameText
{
    private const string SealedSuffix = ".Sealed";

    /// <summary>The name to give to <see cref="ForGame"/> for an item with these attributes: that of the game, or that of its sealed products.</summary>
    public static string WordingOf(string gameName, string? attributesJson) =>
        SealedTradingCardProduct.TryRead(attributesJson) is null ? gameName : gameName + SealedSuffix;

    /// <summary>The key a game words its own way, or the shared key: for a label that is looked up later.</summary>
    public static string KeyForGame(this IStringLocalizer text, string key, string gameName)
    {
        ArgumentNullException.ThrowIfNull(text);

        var keyOfGame = key + "." + gameName;
        return text[keyOfGame].ResourceNotFound ? key : keyOfGame;
    }

    public static string ForGame(this IStringLocalizer text, string key, string gameName, params object[] arguments)
    {
        ArgumentNullException.ThrowIfNull(text);

        var ofGame = text[key + "." + gameName, arguments];
        if (ofGame.ResourceNotFound && gameName.EndsWith(SealedSuffix, StringComparison.Ordinal))
        {
            return text.ForGame(key, gameName[..^SealedSuffix.Length], arguments);
        }

        return ofGame.ResourceNotFound ? text[key, arguments].Value : ofGame.Value;
    }
}
