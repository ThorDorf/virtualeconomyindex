using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Features.PlaceholderHomePage;

/// <summary>
/// Maps <c>GET /</c> to the placeholder document with route order <see cref="RouteOrder"/>, so the first real home page
/// (a Razor page at <c>/</c>, workstream WEB) wins without editing this feature.
/// </summary>
public sealed class PlaceholderHomePageModule : IFeatureModule, IEndpointModule
{
    public const string Path = "/";

    /// <summary>Route order of <c>GET /</c>; higher than any Razor page (order 0), so a page at <c>/</c> wins.</summary>
    public const int RouteOrder = 1000;

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services.AddPlaceholderHomePage(configuration);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<PlaceholderHomePageOptions>>().Value;
        if (!options.Enabled)
        {
            return;
        }

        var document = PlaceholderHomePageDocument.Render(options);
        endpoints
            .MapGet(Path, () => Results.Content(document, PlaceholderHomePageDocument.ContentType))
            .WithOrder(RouteOrder)
            .WithDisplayName("Placeholder home page");
    }
}
