using System.Security.Cryptography;
using System.Text;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>
/// A random value, new at every start of the process, that the crawl sends with each request so that the site's own limit of pages
/// per address lets it through. The crawl runs inside the site's process, so nobody else knows the value: it is not in configuration
/// and must never be logged. A crawl started in another process (<c>--run-job</c>) is limited like any visitor.
/// </summary>
public sealed class LinkGraphCrawlerCredential
{
    public const string HeaderName = "X-Link-Graph-Crawler";

    public string Value { get; } = RandomNumberGenerator.GetHexString(64);

    public bool IsMatch(string? candidate) =>
        candidate is not null && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(candidate), Encoding.UTF8.GetBytes(Value));
}
