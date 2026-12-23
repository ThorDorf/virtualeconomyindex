using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.Advertising.AdSense;
using VirtualEconomyIndex.Web.Features.Advertising.Options;

namespace VirtualEconomyIndex.Web.Features.Advertising.AdsTxt;

/// <summary>Maps <c>GET /ads.txt</c>, where advertisers read who may sell space on the site.</summary>
public sealed class AdsTxtEndpointModule : IEndpointModule
{
    public const string Path = "/ads.txt";

    /// <summary>The record the ads.txt specification names for a site without authorised sellers.</summary>
    public const string PlaceholderRecord = "placeholder.example.com, placeholder, DIRECT, placeholder";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints
            .MapGet(Path, (IOptions<AdsTxtOptions> options, IOptions<AdvertisingOptions> advertising, HttpContext context) =>
            {
                var settings = options.Value;
                if (settings.Mode == AdsTxtMode.Redirect)
                {
                    return Results.Redirect(settings.RedirectUrl, permanent: true);
                }

                IEnumerable<string> records = settings.Mode == AdsTxtMode.Inline
                    ? settings.Lines.Where(line => !string.IsNullOrWhiteSpace(line)).Select(line => line.Trim())
                    : [AdSenseAccount.Publisher(advertising.Value) is { } publisher ? AdSenseAccount.AdsTxtRecord(publisher) : PlaceholderRecord];
                context.Response.Headers.CacheControl = "public, max-age=3600";
                return Results.Text(string.Join('\n', records.Append("OWNERDOMAIN=" + settings.OwnerDomain)) + "\n", "text/plain; charset=utf-8");
            })
            .WithDisplayName("ads.txt");
    }
}
