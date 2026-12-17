using System.Globalization;
using System.Text;
using System.Xml;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>
/// Writes the sitemap index and the sitemap files (playbook sections 4.6 and 4.7): UTF-8 without a byte order mark,
/// <c>&lt;loc&gt;</c> and <c>&lt;lastmod&gt;</c> only, never <c>priority</c> or <c>changefreq</c>.
/// </summary>
public sealed class SitemapXmlWriter
{
    public const string SitemapNamespace = "http://www.sitemaps.org/schemas/sitemap/0.9";
    public const string AlternateNamespace = "http://www.w3.org/1999/xhtml";
    public const string LastModifiedFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

    private readonly IAbsoluteUrlBuilder absoluteUrlBuilder;
    private readonly int maximumUrlsPerFile;
    private readonly List<ISitemapAlternateProvider> alternateProviders;

    public SitemapXmlWriter(
        IAbsoluteUrlBuilder absoluteUrlBuilder,
        IOptions<SitemapOptions> options,
        IEnumerable<ISitemapAlternateProvider> alternateProviders)
    {
        ArgumentNullException.ThrowIfNull(absoluteUrlBuilder);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(alternateProviders);

        this.absoluteUrlBuilder = absoluteUrlBuilder;
        maximumUrlsPerFile = options.Value.MaximumUrlsPerFile;
        this.alternateProviders = alternateProviders.ToList();
    }

    public async Task WriteIndexAsync(Stream stream, IEnumerable<SitemapFile> files)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(files);

        await using var writer = CreateWriter(stream);
        await writer.WriteStartDocumentAsync();
        await writer.WriteStartElementAsync(null, "sitemapindex", SitemapNamespace);
        foreach (var file in files)
        {
            await writer.WriteStartElementAsync(null, "sitemap", null);
            await writer.WriteElementStringAsync(null, "loc", null, absoluteUrlBuilder.Build("/sitemaps/" + file.FileName));
            await writer.WriteElementStringAsync(null, "lastmod", null, FormatLastModified(file.LastModifiedUtc));
            await writer.WriteEndElementAsync();
        }

        await writer.WriteEndElementAsync();
        await writer.WriteEndDocumentAsync();
        await writer.FlushAsync();
    }

    public async Task WriteUrlSetAsync(Stream stream, IAsyncEnumerable<SitemapUrl> urls, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(urls);

        await using var writer = CreateWriter(stream);
        await writer.WriteStartDocumentAsync();
        await writer.WriteStartElementAsync(null, "urlset", SitemapNamespace);
        if (alternateProviders.Count > 0)
        {
            await writer.WriteAttributeStringAsync("xmlns", "xhtml", null, AlternateNamespace);
        }

        var count = 0;
        await foreach (var url in urls.WithCancellation(cancellationToken))
        {
            if (count >= maximumUrlsPerFile)
            {
                throw new InvalidOperationException(
                    $"A sitemap file may hold at most {maximumUrlsPerFile} URLs (Sitemaps:MaximumUrlsPerFile).");
            }

            count++;
            await writer.WriteStartElementAsync(null, "url", null);
            await writer.WriteElementStringAsync(null, "loc", null, absoluteUrlBuilder.Build(url.Path));
            await writer.WriteElementStringAsync(null, "lastmod", null, FormatLastModified(url.LastModifiedUtc));
            foreach (var alternate in alternateProviders.SelectMany(provider => provider.GetAlternates(url.Path)))
            {
                await writer.WriteStartElementAsync("xhtml", "link", AlternateNamespace);
                await writer.WriteAttributeStringAsync(null, "rel", null, "alternate");
                await writer.WriteAttributeStringAsync(null, "hreflang", null, alternate.LanguageTag);
                await writer.WriteAttributeStringAsync(null, "href", null, absoluteUrlBuilder.Build(alternate.Path));
                await writer.WriteEndElementAsync();
            }

            await writer.WriteEndElementAsync();
        }

        await writer.WriteEndElementAsync();
        await writer.WriteEndDocumentAsync();
        await writer.FlushAsync();
    }

    private static string FormatLastModified(DateTime value)
    {
        var utc = value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value;
        return utc.ToString(LastModifiedFormat, CultureInfo.InvariantCulture);
    }

    private static XmlWriter CreateWriter(Stream stream)
    {
        var settings = new XmlWriterSettings
        {
            Async = true,
            Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            CloseOutput = false,
            Indent = false,
        };
        return XmlWriter.Create(stream, settings);
    }
}
