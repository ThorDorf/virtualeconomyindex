using System.Globalization;
using System.Text;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Worker.Scheduling.Hosting;

namespace VirtualEconomyIndex.Web.Seo.Normalisation;

/// <summary>
/// Lower-cases the path, collapses repeated slashes, adds the trailing slash (except for file-like paths, health paths and
/// <c>/jobs/run</c>, because the simply.com URL cron does not follow redirects) and removes <c>page=1</c>, keeping every other parameter in its original order.
/// An address of the data interface is left as it was asked for: a script on another site cannot follow a redirect that does not
/// name it, and a redirect would count as a request.
/// </summary>
public sealed class CanonicalPathResolver : ICanonicalPathResolver
{
    public const string HealthPathPrefix = "/health/";
    public const string ApiPathPrefix = ApiRouteGroups.VersionOnePrefix + "/";
    public const string PageParameterName = "page";
    public const string FirstPageValue = "1";

    public CanonicalUrl Resolve(string path, string queryString)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(queryString);

        if (path.StartsWith(ApiPathPrefix, StringComparison.Ordinal))
        {
            return new CanonicalUrl(path, queryString, Changed: false);
        }

        var canonicalPath = ResolvePath(path);
        var originalQuery = queryString.Length > 0 && queryString[0] != '?' ? "?" + queryString : queryString;
        var canonicalQuery = ResolveQuery(originalQuery);
        var changed = !string.Equals(canonicalPath, path, StringComparison.Ordinal)
            || !string.Equals(canonicalQuery, originalQuery, StringComparison.Ordinal);

        return new CanonicalUrl(canonicalPath, canonicalQuery, changed);
    }

    private static string ResolvePath(string path)
    {
        var lowered = path.ToLower(CultureInfo.InvariantCulture);
        var builder = new StringBuilder(lowered.Length + 1);
        var previousWasSlash = false;
        foreach (var character in lowered)
        {
            if (character == '/')
            {
                if (previousWasSlash)
                {
                    continue;
                }

                previousWasSlash = true;
            }
            else
            {
                previousWasSlash = false;
            }

            builder.Append(character);
        }

        if (builder.Length == 0 || builder[0] != '/')
        {
            builder.Insert(0, '/');
        }

        var collapsed = builder.ToString();
        if (collapsed.EndsWith('/')
            || collapsed.StartsWith(HealthPathPrefix, StringComparison.Ordinal)
            || string.Equals(collapsed, JobRunEndpointModule.Path, StringComparison.Ordinal))
        {
            return collapsed;
        }

        var lastSegment = collapsed[(collapsed.LastIndexOf('/') + 1)..];
        return lastSegment.Contains('.') ? collapsed : collapsed + "/";
    }

    private static string ResolveQuery(string query)
    {
        if (query.Length <= 1)
        {
            return string.Empty;
        }

        var kept = query[1..]
            .Split('&')
            .Where(pair => !IsFirstPageParameter(pair))
            .ToArray();
        return kept.Length == 0 ? string.Empty : "?" + string.Join('&', kept);
    }

    private static bool IsFirstPageValue(string value) => string.Equals(value, FirstPageValue, StringComparison.Ordinal);

    private static bool IsFirstPageParameter(string pair)
    {
        var separatorIndex = pair.IndexOf('=', StringComparison.Ordinal);
        if (separatorIndex < 0)
        {
            return false;
        }

        return string.Equals(pair[..separatorIndex], PageParameterName, StringComparison.Ordinal)
            && IsFirstPageValue(pair[(separatorIndex + 1)..]);
    }
}
