namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>Where the mail of an address is read on the web.</summary>
public sealed record Mailbox(string Name, string Url)
{
    private static readonly Dictionary<string, Mailbox> ByDomain = Build(
        (new Mailbox("Gmail", "https://mail.google.com/mail/u/0/#search/virtualeconomyindex+in%3Aanywhere"), ["gmail.com", "googlemail.com"]),
        (new Mailbox("Outlook", "https://outlook.live.com/mail/0/"), ["outlook.com", "hotmail.com", "live.com", "msn.com", "hotmail.co.uk", "hotmail.fr", "hotmail.de", "live.dk", "outlook.dk", "hotmail.dk"]),
        (new Mailbox("Yahoo Mail", "https://mail.yahoo.com/"), ["yahoo.com", "ymail.com", "yahoo.co.uk", "yahoo.fr", "yahoo.de"]),
        (new Mailbox("iCloud Mail", "https://www.icloud.com/mail/"), ["icloud.com", "me.com", "mac.com"]),
        (new Mailbox("Proton Mail", "https://mail.proton.me/"), ["proton.me", "protonmail.com", "pm.me"]));

    /// <summary>The mailbox of a well-known provider, or null.</summary>
    public static Mailbox? Of(string? address) =>
        address is null ? null : ByDomain.GetValueOrDefault(address[(address.LastIndexOf('@') + 1)..].ToLowerInvariant());

    private static Dictionary<string, Mailbox> Build(params (Mailbox Mailbox, string[] Domains)[] providers) =>
        providers.SelectMany(provider => provider.Domains, (provider, domain) => (domain, provider.Mailbox)).ToDictionary(entry => entry.domain, entry => entry.Mailbox, StringComparer.Ordinal);
}
