using System.Globalization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>One item in a row of pictures.</summary>
public sealed record RobloxTile(string Name, string? Path, string? Picture, string? Price, IReadOnlyList<string> Lines)
{
    /// <summary>A game with the number of prices on its page.</summary>
    public static RobloxTile OfGame(RobloxItem game, RobloxPriceStore store, string countText)
    {
        ArgumentNullException.ThrowIfNull(game);
        ArgumentNullException.ThrowIfNull(store);
        var count = store.Items.Count(item => item.Kind == game.Slug && item.Price is not null);
        return new RobloxTile(game.Name, game.Path, game.Picture, null, [string.Format(CultureInfo.InvariantCulture, countText, count)]);
    }
}

/// <summary>What Robux cost in dollars.</summary>
public static class RobloxDollars
{
    private const decimal WholeDollarsFrom = 100m;

    /// <summary>About what the Robux cost, without cents where they would only pretend to be exact.</summary>
    public static string FormatRobuxInDollars(this IDisplayFormatter formatter, long robux, RobloxOptions options)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        ArgumentNullException.ThrowIfNull(options);
        var dollars = robux * options.DollarsPerRobux;
        return dollars < WholeDollarsFrom ? formatter.FormatPrice(dollars, "USD") : "$" + RobloxItem.Robux((long)decimal.Round(dollars));
    }
}
