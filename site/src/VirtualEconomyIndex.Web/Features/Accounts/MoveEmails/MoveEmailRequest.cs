using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using VirtualEconomyIndex.Web.Pages.Account.Watchlist;

namespace VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

/// <summary>
/// The wish for emails about a watchlist, as a sign-in link carries it in its return path. It holds the items too, because the link is
/// often opened on another device than the one with the list.
/// </summary>
/// <param name="VariantIdentifiers">The items of the list.</param>
public sealed record MoveEmailRequest(IReadOnlyList<int> VariantIdentifiers)
{
    public const string Parameter = "emails";
    public const string OnValue = "on";

    /// <summary>The list, with the emails switched on.</summary>
    public const string DonePath = IndexModel.PagePath + "?" + Parameter + "=" + OnValue;

    private const string ItemsParameter = "items";
    private const char Separator = '.';

    /// <summary>What fits into a return path. The rest of a longer list follows when its browser opens the list again.</summary>
    private const int MaximumItemsLength = 700;

    /// <summary>The wish in the return path of a sign-in link, or null when it leads somewhere else.</summary>
    public static MoveEmailRequest? FromReturnPath(string returnPath)
    {
        ArgumentNullException.ThrowIfNull(returnPath);
        var queryStart = returnPath.IndexOf('?', StringComparison.Ordinal);
        if (queryStart < 0 || returnPath[..queryStart] != IndexModel.PagePath)
        {
            return null;
        }

        var query = QueryHelpers.ParseQuery(returnPath[queryStart..]);
        return query.TryGetValue(Parameter, out var wish) && wish == OnValue && query.TryGetValue(ItemsParameter, out var items)
            ? new MoveEmailRequest([.. items.ToString().Split(Separator).Select(Read).OfType<int>().Distinct()])
            : null;
    }

    public string ToPath()
    {
        var items = string.Join(Separator, VariantIdentifiers.Select(identifier => identifier.ToString(CultureInfo.InvariantCulture)));
        if (items.Length > MaximumItemsLength)
        {
            items = items[..items.LastIndexOf(Separator, MaximumItemsLength)];
        }

        return QueryHelpers.AddQueryString(DonePath, ItemsParameter, items);
    }

    private static int? Read(string value) => int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var identifier) ? identifier : null;
}
