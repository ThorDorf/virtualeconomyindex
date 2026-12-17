using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.Head;

/// <summary>Writes the title, meta description, canonical link and robots meta.</summary>
public sealed class CoreHeadContributor : ISeoHeadContributor
{
    public const int ContributorOrder = 100;

    private readonly IAbsoluteUrlBuilder absoluteUrlBuilder;
    private readonly RobotsDirectiveResolver robotsDirectiveResolver;
    private readonly IOptions<SeoOptions> options;

    public CoreHeadContributor(
        IAbsoluteUrlBuilder absoluteUrlBuilder,
        RobotsDirectiveResolver robotsDirectiveResolver,
        IOptions<SeoOptions> options)
    {
        this.absoluteUrlBuilder = absoluteUrlBuilder;
        this.robotsDirectiveResolver = robotsDirectiveResolver;
        this.options = options;
    }

    public int Order => ContributorOrder;

    public void Contribute(PageMetadata metadata, HttpContext httpContext, IHtmlContentBuilder output)
    {
        ArgumentNullException.ThrowIfNull(metadata);
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(output);

        var encoder = HtmlEncoder.Default;

        output.AppendHtml("<title>").Append(metadata.Title).AppendHtml("</title>\n");

        if (!string.IsNullOrEmpty(metadata.Description))
        {
            output.AppendHtml("<meta name=\"description\" content=\"")
                .AppendHtml(encoder.Encode(metadata.Description))
                .AppendHtml("\">\n");
        }

        output.AppendHtml("<link rel=\"canonical\" href=\"")
            .AppendHtml(encoder.Encode(absoluteUrlBuilder.Build(ResolveCanonicalPath(metadata, httpContext))))
            .AppendHtml("\">\n");

        output.AppendHtml("<meta name=\"robots\" content=\"")
            .AppendHtml(encoder.Encode(robotsDirectiveResolver.Resolve(metadata, options.Value)))
            .AppendHtml("\">\n");
    }

    private static string ResolveCanonicalPath(PageMetadata metadata, HttpContext httpContext)
    {
        if (!string.IsNullOrEmpty(metadata.CanonicalPath))
        {
            return metadata.CanonicalPath;
        }

        var requestPath = httpContext.Request.Path.Value;
        return string.IsNullOrEmpty(requestPath) ? "/" : requestPath.ToLowerInvariant();
    }
}
