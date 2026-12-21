using System.Net;
using System.Xml.Linq;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>Reads the sitemap index of an origin and every file it lists.</summary>
internal static class SitemapReader
{
    private static readonly XNamespace Sitemap = SitemapXmlWriter.SitemapNamespace;

    /// <summary>
    /// The URLs of every file, as listed. A file is requested from <paramref name="origin"/> by its path, so a local
    /// origin can be checked although its sitemaps name the public origin.
    /// </summary>
    public static async Task<(IReadOnlyList<IReadOnlyList<Uri>> Files, IReadOnlyList<string> Problems)> ReadAsync(
        HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        var files = new List<IReadOnlyList<Uri>>();
        var problems = new List<string>();
        foreach (var file in await ReadLocationsAsync(client, origin, SitemapEndpointModule.IndexPath, "sitemap", problems, cancellationToken))
        {
            files.Add(await ReadLocationsAsync(client, origin, file.PathAndQuery, "url", problems, cancellationToken));
        }

        return (files, problems);
    }

    private static async Task<List<Uri>> ReadLocationsAsync(
        HttpClient client, Uri origin, string path, string elementName, List<string> problems, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync(new Uri(origin, path), cancellationToken);
        if (response.StatusCode != HttpStatusCode.OK)
        {
            problems.Add($"{path} answered {(int)response.StatusCode}");
            return [];
        }

        var document = XDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        return document.Root!
            .Elements(Sitemap + elementName)
            .Select(element => new Uri(element.Element(Sitemap + "loc")!.Value, UriKind.Absolute))
            .ToList();
    }
}
