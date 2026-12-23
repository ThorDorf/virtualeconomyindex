using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Pages.Account.Watchlist;

/// <summary>Which addresses can be on a watchlist: an item page, the page of one version of it, or a case page (decisions URL-1 and URL-2).</summary>
public static partial class WatchedAddress
{
    /// <summary>The pattern, valid in C# and in JavaScript, where <c>watch-button.js</c> uses it to find the cards that get a star.</summary>
    public const string Pattern = "^/[a-z0-9-]{1,64}/(items/[a-z0-9-]{1,160}/([a-z0-9-]{1,160}/)?|cases/[a-z0-9-]{1,160}/)$";

    public static bool IsValid(string? path) => path is not null && Expression().IsMatch(path);

    [GeneratedRegex(Pattern, RegexOptions.CultureInvariant)]
    private static partial Regex Expression();
}
