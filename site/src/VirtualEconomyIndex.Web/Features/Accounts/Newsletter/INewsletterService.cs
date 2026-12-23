using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Accounts.Newsletter;

/// <summary>The list of readers of the weekly email. Nobody is on it before pressing the button behind the link in our email.</summary>
public interface INewsletterService
{
    /// <summary>
    /// Sends the link that confirms the address. False when the visitor or the address asked too often. An address that is on the
    /// list already gets nothing, and the answer is the same, so it tells nothing about anybody.
    /// </summary>
    Task<bool> RequestAsync(string address, NewsletterSourceName source, HttpContext httpContext);

    /// <summary>Whether the link of the confirmation email still works.</summary>
    Task<bool> CanConfirmAsync(string? token, CancellationToken cancellationToken);

    Task<bool> ConfirmAsync(string? token, CancellationToken cancellationToken);

    /// <summary>Whether the link belongs to a reader, also to one who has left already.</summary>
    Task<bool> IsReaderAsync(string? unsubscribeToken, CancellationToken cancellationToken);

    /// <summary>Takes the reader off the list, together with an email that still waits. True also when the reader had left already.</summary>
    Task<bool> UnsubscribeAsync(string? unsubscribeToken, CancellationToken cancellationToken);

    /// <summary>Whether this confirmed address gets the weekly email.</summary>
    Task<bool> IsSubscribedAsync(string address, CancellationToken cancellationToken);

    /// <summary>Takes a signed-in reader off the list.</summary>
    Task StopAsync(string address, CancellationToken cancellationToken);
}
