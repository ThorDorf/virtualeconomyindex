using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Advertising.Options;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Features.Advertising.AdSense;

/// <summary>Writes the tag by which Google AdSense recognises the owner of the site. It loads nothing.</summary>
public sealed class AdSenseOwnershipHeadContributor(IOptions<AdvertisingOptions> options) : ISeoHeadContributor
{
    public int Order => 900;

    public void Contribute(PageMetadata metadata, HttpContext httpContext, IHtmlContentBuilder output)
    {
        ArgumentNullException.ThrowIfNull(output);

        if (AdSenseAccount.Publisher(options.Value) is { } publisher)
        {
            output.AppendHtml("<meta name=\"google-adsense-account\" content=\"").Append(AdSenseAccount.Client(publisher)).AppendHtml("\">\n");
        }
    }
}
