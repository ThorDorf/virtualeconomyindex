using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.OpenGraph;

/// <summary>
/// Writes the Open Graph and social card tags of playbook section 3.7 for every page. The static site card is used until
/// a page supplies its own image.
/// </summary>
public sealed class OpenGraphHeadContributor : ISeoHeadContributor
{
    public const int ContributorOrder = 200;

    /// <summary>Dimensions of the social card (design system section 1.4).</summary>
    public const int SocialImageWidth = 1200;
    public const int SocialImageHeight = 630;

    /// <summary>The locale of every page (playbook 3.7).</summary>
    public const string Locale = "en_US";

    /// <summary>The Twitter card type of every page (playbook 3.7).</summary>
    public const string TwitterCard = "summary_large_image";

    private const string ArticleType = "article";
    private const string PublicationTimeFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";
    private const string BrandSeparator = " - ";

    private readonly IAbsoluteUrlBuilder absoluteUrlBuilder;
    private readonly IOptions<SeoOptions> options;
    private readonly PageShareCardStore shareCards;

    public OpenGraphHeadContributor(IAbsoluteUrlBuilder absoluteUrlBuilder, IOptions<SeoOptions> options, PageShareCardStore shareCards)
    {
        this.shareCards = shareCards ?? throw new ArgumentNullException(nameof(shareCards));
        this.absoluteUrlBuilder = absoluteUrlBuilder ?? throw new ArgumentNullException(nameof(absoluteUrlBuilder));
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public int Order => ContributorOrder;

    public void Contribute(PageMetadata metadata, HttpContext httpContext, IHtmlContentBuilder output)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(output);

        var seoOptions = options.Value;
        var openGraph = metadata.OpenGraph;

        WriteProperty(output, "og:site_name", seoOptions.SiteName);
        WriteProperty(output, "og:type", openGraph.Type);
        WriteProperty(output, "og:title", RemoveBrandSuffix(metadata.Title));
        if (!string.IsNullOrEmpty(metadata.Description))
        {
            WriteProperty(output, "og:description", metadata.Description);
        }

        var canonicalPath = ResolveCanonicalPath(metadata, httpContext);
        var cardPath = openGraph.ImagePath is null && openGraph.Card is { } card
            ? shareCards.Keep(canonicalPath, card, isWholePage: !httpContext.Request.QueryString.HasValue)
            : null;
        WriteProperty(output, "og:url", absoluteUrlBuilder.Build(canonicalPath));
        WriteProperty(
            output,
            "og:image",
            absoluteUrlBuilder.Build(openGraph.ImagePath ?? cardPath ?? seoOptions.DefaultSocialImagePath));
        WriteProperty(output, "og:image:width", SocialImageWidth.ToString(CultureInfo.InvariantCulture));
        WriteProperty(output, "og:image:height", SocialImageHeight.ToString(CultureInfo.InvariantCulture));
        WriteProperty(output, "og:image:alt", openGraph.ImageAlternativeText ?? (cardPath is null ? null : openGraph.Card?.Title) ?? seoOptions.SiteName);
        WriteProperty(output, "og:locale", Locale);
        WriteName(output, "twitter:card", TwitterCard);

        if (string.Equals(openGraph.Type, ArticleType, StringComparison.Ordinal))
        {
            WriteArticleTags(openGraph, output);
        }
    }

    private void WriteArticleTags(OpenGraphMetadata openGraph, IHtmlContentBuilder output)
    {
        if (openGraph.PublishedAtUtc is { } published)
        {
            WriteProperty(output, "article:published_time", FormatPublicationTime(published));
        }

        if (openGraph.ModifiedAtUtc is { } modified)
        {
            WriteProperty(output, "article:modified_time", FormatPublicationTime(modified));
        }

        if (openGraph.AuthorPath is not null)
        {
            WriteProperty(output, "article:author", absoluteUrlBuilder.Build(openGraph.AuthorPath));
        }
    }

    private string RemoveBrandSuffix(string title)
    {
        var suffix = BrandSeparator + options.Value.SiteName;
        return title.EndsWith(suffix, StringComparison.Ordinal)
            ? title[..^suffix.Length]
            : title;
    }

    /// <summary>
    /// The same rule as the canonical link of <c>CoreHeadContributor</c>, so that <c>og:url</c> equals the canonical link.
    /// </summary>
    private static string ResolveCanonicalPath(PageMetadata metadata, HttpContext httpContext)
    {
        if (!string.IsNullOrEmpty(metadata.CanonicalPath))
        {
            return metadata.CanonicalPath;
        }

        var requestPath = httpContext.Request.Path.Value;
        return string.IsNullOrEmpty(requestPath) ? "/" : requestPath.ToLowerInvariant();
    }

    private static string FormatPublicationTime(DateTime value) =>
        value.ToString(PublicationTimeFormat, CultureInfo.InvariantCulture);

    private static void WriteProperty(IHtmlContentBuilder output, string property, string content) =>
        WriteMeta(output, "property", property, content);

    private static void WriteName(IHtmlContentBuilder output, string name, string content) =>
        WriteMeta(output, "name", name, content);

    private static void WriteMeta(IHtmlContentBuilder output, string attribute, string key, string content)
    {
        var encoder = HtmlEncoder.Default;
        output.AppendHtml("<meta " + attribute + "=\"")
            .AppendHtml(encoder.Encode(key))
            .AppendHtml("\" content=\"")
            .AppendHtml(encoder.Encode(content))
            .AppendHtml("\">\n");
    }
}
