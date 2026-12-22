using System.Net;
using System.Text.RegularExpressions;

namespace VirtualEconomyIndex.Web.Seo.LaunchChecklist.Checks;

/// <summary>
/// <c>/</c> and one item page of the sitemap are public and set no cookie, with and without a cookie in the request;
/// the search page is <c>private, no-store</c> (decision HOST-2).
/// </summary>
public sealed partial class CacheAndCookieCheck : ILaunchCheck
{
    public const string CheckName = "CacheAndCookieCheck";

    private const string SearchPath = "/search/?q=test";

    private const string RequestCookie = "launch-check=1";

    public string Name => CheckName;

    public async Task<LaunchCheckResult> RunAsync(HttpClient client, Uri origin, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(origin);

        var (files, readProblems) = await SitemapReader.ReadAsync(client, origin, cancellationToken);
        var problems = new List<string>(readProblems);
        var paths = new List<string> { "/" };
        var itemPath = files.SelectMany(file => file).Select(address => address.AbsolutePath).FirstOrDefault(path => ItemPath().IsMatch(path));
        if (itemPath is null)
        {
            problems.Add("the sitemap lists no item page");
        }
        else
        {
            paths.Add(itemPath);
        }

        foreach (var path in paths)
        {
            foreach (var withCookie in new[] { false, true })
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(origin, path));
                if (withCookie)
                {
                    request.Headers.TryAddWithoutValidation("Cookie", RequestCookie);
                }

                using var response = await client.SendAsync(request, cancellationToken);
                var label = withCookie ? path + " with a cookie" : path;
                var cacheControl = CacheControl(response);
                if (response.StatusCode != HttpStatusCode.OK || !cacheControl.StartsWith("public", StringComparison.Ordinal))
                {
                    problems.Add($"{label} answered {(int)response.StatusCode} with Cache-Control '{cacheControl}', expected public");
                }

                if (response.Headers.Contains("Set-Cookie"))
                {
                    problems.Add($"{label} sets a cookie");
                }
            }
        }

        using var search = await client.GetAsync(new Uri(origin, SearchPath), cancellationToken);
        var searchCaching = search.Headers.CacheControl;
        if (searchCaching is not { Private: true, NoStore: true })
        {
            problems.Add($"{SearchPath} answered {(int)search.StatusCode} with Cache-Control '{CacheControl(search)}', expected private, no-store");
        }

        return LaunchCheckResults.From(Name, problems, $"{string.Join(" and ", paths)} are public without cookies; search is private");
    }

    private static string CacheControl(HttpResponseMessage response) =>
        response.Headers.NonValidated.TryGetValues("Cache-Control", out var values) ? values.ToString() : string.Empty;

    [GeneratedRegex("^/[a-z0-9-]+/items/[a-z0-9-]+/$", RegexOptions.CultureInvariant)]
    private static partial Regex ItemPath();
}
