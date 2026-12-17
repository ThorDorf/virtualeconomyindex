using System.Net.Mime;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>Maps <c>GET /sitemap.xml</c> and <c>GET /sitemaps/{fileName}.xml</c> (playbook section 4.6).</summary>
public sealed partial class SitemapEndpointModule : IEndpointModule
{
    public const string IndexPath = "/sitemap.xml";
    public const string FileRoute = "/sitemaps/{fileName}";
    private const string ContentType = MediaTypeNames.Application.Xml + "; charset=utf-8";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints.MapGet(IndexPath, WriteIndexAsync).CacheOutput(OutputCachePolicyNames.Sitemap);
        endpoints.MapGet(FileRoute, WriteFileAsync).CacheOutput(OutputCachePolicyNames.Sitemap);
    }

    private static async Task WriteIndexAsync(
        HttpContext context,
        SitemapFileCatalogue catalogue,
        SitemapXmlWriter writer,
        IOptions<CachingOptions> cachingOptions)
    {
        var cancellationToken = context.RequestAborted;
        var files = new List<SitemapFile>();
        foreach (var entry in await catalogue.GetFilesAsync(cancellationToken))
        {
            if (await SitemapFileCatalogue.HasUrlsAsync(entry, cancellationToken))
            {
                files.Add(entry.File);
            }
        }

        SetHeaders(context, cachingOptions.Value);
        await writer.WriteIndexAsync(context.Response.Body, files);
    }

    private static async Task WriteFileAsync(
        HttpContext context,
        string fileName,
        SitemapFileCatalogue catalogue,
        SitemapXmlWriter writer,
        IOptions<CachingOptions> cachingOptions)
    {
        var cancellationToken = context.RequestAborted;
        var entry = FileNamePattern().IsMatch(fileName)
            ? (await catalogue.GetFilesAsync(cancellationToken))
                .FirstOrDefault(candidate => string.Equals(candidate.File.FileName, fileName, StringComparison.Ordinal))
            : null;
        if (entry is null)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        SetHeaders(context, cachingOptions.Value);
        await writer.WriteUrlSetAsync(
            context.Response.Body,
            entry.Provider.GetUrlsAsync(fileName, cancellationToken),
            cancellationToken);
    }

    private static void SetHeaders(HttpContext context, CachingOptions cachingOptions)
    {
        var browserMaximumAgeSeconds = cachingOptions.Policies[OutputCachePolicyNames.Sitemap].BrowserMaximumAgeSeconds;
        context.Response.ContentType = ContentType;
        context.Response.Headers.CacheControl = $"public, max-age={browserMaximumAgeSeconds}";
    }

    /// <summary>A sitemap file name: lower-case letters, digits and hyphens, then <c>.xml</c>.</summary>
    [GeneratedRegex("^[a-z0-9-]+\\.xml$", RegexOptions.CultureInvariant)]
    private static partial Regex FileNamePattern();
}
