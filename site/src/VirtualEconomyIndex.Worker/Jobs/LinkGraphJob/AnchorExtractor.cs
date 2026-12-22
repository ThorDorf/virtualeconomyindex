using AngleSharp.Html.Parser;

namespace VirtualEconomyIndex.Worker.Jobs.LinkGraphJob;

/// <summary>Reads the internal links of one rendered page (search playbook section 6.6).</summary>
public static class AnchorExtractor
{
    /// <summary>The length of <c>internal_links.target_url_path</c>; no page of the site has a longer path.</summary>
    internal const int MaximumPathLength = 255;

    private static readonly string[] SkippedPathPrefixes = ["/go/", "/account/", "/search/"];

    /// <summary>
    /// Every <c>a[href]</c> that is relative or on <paramref name="publicHost"/>, as its normalised path with the number of times
    /// the page links to it. Links to <c>/go/</c>, <c>/account/</c> and <c>/search/</c> and links that are not web addresses are skipped.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Extract(string html, string pagePath, string publicHost)
    {
        ArgumentNullException.ThrowIfNull(html);
        ArgumentNullException.ThrowIfNull(pagePath);
        ArgumentException.ThrowIfNullOrEmpty(publicHost);

        var pageAddress = new Uri(Uri.UriSchemeHttps + Uri.SchemeDelimiter + publicHost + pagePath);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        using var document = new HtmlParser().ParseDocument(html);
        foreach (var anchor in document.QuerySelectorAll("a[href]"))
        {
            if (Normalise(anchor.GetAttribute("href"), pageAddress, publicHost) is { } path)
            {
                counts[path] = counts.GetValueOrDefault(path) + 1;
            }
        }

        return counts;
    }

    /// <summary>
    /// The path of an internal address without fragment and query string and with a trailing slash; null when the address is not
    /// followed. A path whose last segment is a file name (<c>/sitemaps/static-1.xml</c>) keeps its form: it is not a page.
    /// </summary>
    internal static string? Normalise(string? address, Uri pageAddress, string publicHost)
    {
        if (address is null
            || !Uri.TryCreate(pageAddress, address.Trim(), out var target)
            || (target.Scheme != Uri.UriSchemeHttps && target.Scheme != Uri.UriSchemeHttp)
            || !string.Equals(target.Host, publicHost, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var path = target.AbsolutePath;
        var lastSegment = path[(path.LastIndexOf('/') + 1)..];
        if (lastSegment.Length > 0 && !lastSegment.Contains('.', StringComparison.Ordinal))
        {
            path += "/";
        }

        return path.Length > MaximumPathLength || SkippedPathPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal))
            ? null
            : path;
    }
}
