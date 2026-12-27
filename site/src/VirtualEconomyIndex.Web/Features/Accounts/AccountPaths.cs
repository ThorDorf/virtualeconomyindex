using Microsoft.AspNetCore.WebUtilities;

namespace VirtualEconomyIndex.Web.Features.Accounts;

/// <summary>The paths of the account pages.</summary>
public static class AccountPaths
{
    public const string Overview = "/account/";
    public const string SignIn = "/account/sign-in/";
    public const string SignInSent = "/account/sign-in/sent/";
    public const string SignInConfirm = "/account/sign-in/confirm/";
    public const string Alerts = "/account/alerts/";
    public const string AlertForm = "/account/alerts/create/";
    public const string Settings = "/account/settings/";
    public const string Delete = "/account/delete/";
    public const string Deleted = "/account/deleted/";

    /// <summary>The free key of the data interface.</summary>
    public const string DataKey = "/account/api-keys/";

    public const string Newsletter = "/account/newsletter/";

    public const string NewsletterConfirm = "/account/newsletter/confirm/";

    public const string NewsletterUnsubscribe = "/account/newsletter/unsubscribe/";

    /// <summary>Where the link at the end of an email about the watchlist leads.</summary>
    public const string MoveEmailsStop = "/account/watchlist/stop-emails/";

    /// <summary>The query parameter that holds where a visitor goes after signing in.</summary>
    public const string ReturnParameter = "return";

    private const int MaximumReturnLength = 800;

    /// <summary>
    /// The path when it is an account page of this site, otherwise the overview. An address from outside never gets through,
    /// so a sign-in link cannot be used to send somebody elsewhere.
    /// </summary>
    public static string ReturnPathOrDefault(string? path) =>
        path is { Length: <= MaximumReturnLength }
        && path.StartsWith(Overview, StringComparison.Ordinal)
        && !path.StartsWith(SignIn, StringComparison.Ordinal)
        && !path.Contains('\\', StringComparison.Ordinal)
        && !path.Contains("//", StringComparison.Ordinal)
        && !path.Contains("..", StringComparison.Ordinal)
        && !path.Any(char.IsControl)
            ? path
            : Overview;

    public static string SignInWithReturn(string returnPath) => QueryHelpers.AddQueryString(SignIn, ReturnParameter, returnPath);
}
