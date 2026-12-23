using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Data.Identity;

namespace VirtualEconomyIndex.Web.Features.Accounts.SignIn;

/// <summary>Sign-in by a one-time link in an email (decision TECH-11). There are no passwords.</summary>
public interface IMagicLinkService
{
    /// <summary>
    /// Queues a link for this address and sends it as soon as the response is out. The result is
    /// false when the address or the visitor asked too often; it is the same with and without an account, so it tells nothing about one.
    /// </summary>
    /// <param name="address">A valid email address.</param>
    /// <param name="returnPath">Where the link leads after signing in.</param>
    /// <param name="alert">The alert the link saves besides signing in, or null.</param>
    /// <param name="httpContext">The request; the email leaves after its response.</param>
    Task<bool> RequestAsync(string address, string returnPath, MagicLinkAlert? alert, HttpContext httpContext);

    /// <summary>The address of a link that can still be used, or null. Using it is <see cref="ConsumeAsync"/>.</summary>
    Task<string?> FindAddressAsync(string? token, CancellationToken cancellationToken);

    /// <summary>The address of a link that is used or expired, so that a new one can go there; null when the link is unknown or still works.</summary>
    Task<string?> FindAddressOfSpentAsync(string? token, CancellationToken cancellationToken);

    /// <summary>
    /// Uses the link: the account, created at the first sign-in, or null when the link is unknown, expired or used. A link works
    /// once, also when it is pressed twice at the same time.
    /// </summary>
    Task<ApplicationUser?> ConsumeAsync(string? token, CancellationToken cancellationToken);
}
