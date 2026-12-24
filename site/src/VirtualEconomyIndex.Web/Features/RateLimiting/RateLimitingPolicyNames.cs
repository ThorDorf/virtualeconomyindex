namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>
/// The named rate limiters of architecture section 3.8. Each has its <c>RateLimiting:&lt;Name&gt;</c> entry in
/// <c>Configuration/Web.RateLimiting.json</c>; the application does not start when one is missing.
/// </summary>
public static class RateLimitingPolicyNames
{
    /// <summary>Per address, every request except <c>/health</c> and <c>/jobs/run</c> (the global limiter).</summary>
    public const string Pages = "Pages";

    /// <summary>Per address, search pages and suggestions.</summary>
    public const string Search = "Search";

    /// <summary>Per address, sign-in starts, owner-key attempts and every call of <c>/jobs/run</c>.</summary>
    public const string SignIn = "SignIn";

    /// <summary>Per email address, through <see cref="IRateLimitGate"/>.</summary>
    public const string MagicLink = "MagicLink";

    /// <summary>Per network and day, sign-in links to any address, through <see cref="IRateLimitGate"/>. It protects the daily quota of the email provider.</summary>
    public const string MagicLinkNetwork = "MagicLinkNetwork";

    /// <summary>Per signed-in user (per address when nobody is signed in), POST under <c>/account/</c>.</summary>
    public const string AccountWrite = "AccountWrite";

    /// <summary>Per address, profiles submitted to the inventory value tool.</summary>
    public const string InventoryLookup = "InventoryLookup";

    /// <summary>The text of an inventory that a visitor brings along; it costs no request to Steam.</summary>
    public const string InventoryText = "InventoryText";

    /// <summary>Per address.</summary>
    public const string NewsletterSignUp = "NewsletterSignUp";

    /// <summary>Per address, share-card images not served from cache.</summary>
    public const string ShareCard = "ShareCard";

    public static IReadOnlyList<string> All { get; } =
        [Pages, Search, SignIn, MagicLink, MagicLinkNetwork, AccountWrite, InventoryLookup, InventoryText, NewsletterSignUp, ShareCard];
}
