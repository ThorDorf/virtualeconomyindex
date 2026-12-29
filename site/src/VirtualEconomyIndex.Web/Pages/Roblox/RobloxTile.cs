using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>One item in a row of pictures.</summary>
public sealed record RobloxTile(string Name, string? Path, string? Picture, string Price, IReadOnlyList<string> Lines);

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
