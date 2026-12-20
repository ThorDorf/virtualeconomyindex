using Microsoft.AspNetCore.Html;
using System.Text.Encodings.Web;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Seo.CrawlerHits;

namespace VirtualEconomyIndex.Web.Pages.Legal.Document;

/// <summary><c>{{user-agent}}</c>: the user-agent string the site sends to data sources (<c>Ingestion:UserAgent</c>), HTML-encoded.</summary>
public sealed class UserAgentShortCodeResolver(IConfiguration configuration) : InlineShortCodeResolver("user-agent")
{
    protected override ValueTask<IHtmlContent?> ResolveValueAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        var value = configuration[CrawlerHitsServiceCollectionExtensions.UserAgentConfigurationKey];
        if (!HasArguments(invocation, 0) || string.IsNullOrWhiteSpace(value))
        {
            return Result(null);
        }

        return Result(new HtmlString(HtmlEncoder.Default.Encode(value)));
    }
}
