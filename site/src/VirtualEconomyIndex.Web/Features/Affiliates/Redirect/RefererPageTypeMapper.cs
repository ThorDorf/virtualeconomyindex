namespace VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

/// <summary>
/// Maps the <c>Referer</c> of a click to a <see cref="RefererPageType"/> by the URL patterns of decisions section 5. Only a referrer of
/// the same origin (scheme, host and port) as the request is read; anything else is <see cref="RefererPageType.Unknown"/>. The game
/// segment is not checked, because new games reuse every template under <c>/{game}/</c> (decision URL-1).
/// </summary>
public static class RefererPageTypeMapper
{
    private const string MarketplacesSegment = "marketplaces";
    private const string ComparisonSeparator = "-vs-";

    public static RefererPageType Map(string? referer, HttpRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrEmpty(referer) || !Uri.TryCreate(referer, UriKind.Absolute, out var refererUrl) || !IsSameOrigin(refererUrl, request))
        {
            return RefererPageType.Unknown;
        }

        return MapPath(refererUrl.AbsolutePath);
    }

    public static RefererPageType MapPath(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        if (!path.EndsWith('/'))
        {
            return RefererPageType.Unknown;
        }

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length == 2 && segments[0] == MarketplacesSegment)
        {
            return segments[1].Contains(ComparisonSeparator, StringComparison.Ordinal)
                ? RefererPageType.MarketplaceComparison
                : RefererPageType.Marketplace;
        }

        if (segments.Length < 3 || segments[0] == MarketplacesSegment)
        {
            return RefererPageType.Unknown;
        }

        return (segments[1], segments.Length) switch
        {
            ("items", 3) => RefererPageType.Item,
            ("items", 4) => RefererPageType.Variant,
            ("cases", 3) => RefererPageType.Container,
            ("collections", 3) => RefererPageType.Collection,
            ("tools", 3) => RefererPageType.Tool,
            _ => RefererPageType.Unknown,
        };
    }

    private static bool IsSameOrigin(Uri refererUrl, HttpRequest request)
    {
        if (!request.Host.HasValue || !string.Equals(refererUrl.Scheme, request.Scheme, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var requestPort = request.Host.Port
            ?? (string.Equals(request.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ? 443 : 80);
        return string.Equals(refererUrl.Host, request.Host.Host, StringComparison.OrdinalIgnoreCase) && refererUrl.Port == requestPort;
    }
}
