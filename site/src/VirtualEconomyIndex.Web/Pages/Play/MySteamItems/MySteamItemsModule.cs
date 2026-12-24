using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>Registers "My Steam items" and its two pictures.</summary>
public sealed class MySteamItemsModule : IFeatureModule, IEndpointModule
{
    private const string PictureType = "image/png";

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<MySteamItemsOptions>()
            .Bind(configuration.GetSection(MySteamItemsOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddSingleton<MySteamItemsStore>();
        services.AddSingleton<MySteamItemsReader>();
        services.AddSingleton<MySteamItemsLine>();
        services.AddHostedService(provider => provider.GetRequiredService<MySteamItemsLine>());
        services.AddSingleton<MySteamItemsExample>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<INavigationEntryProvider, MySteamItemsNavigationEntryProvider>());
        services.TryAddEnumerable(ServiceDescriptor.Scoped<IStaticSitemapPathSource, MySteamItemsSitemapPathSource>());
        services.AddScoped<MySteamItemsPrices>();
        services.AddScoped<MySteamItemsPicture>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (!endpoints.ServiceProvider.GetRequiredService<IConfiguration>().GetValue<bool>(MySteamItemsOptions.EnabledKey))
        {
            return;
        }

        endpoints.MapGet(MySteamItemsPaths.ExamplePicture, async (
            HttpContext context, MySteamItemsExample example, MySteamItemsPrices prices, MySteamItemsPicture picture) =>
        {
            if (await example.GetPictureAsync(prices, picture, context.RequestAborted) is not { } drawn)
            {
                return Results.NotFound();
            }

            context.Response.Headers.CacheControl = "public, max-age=3600";
            return Results.Bytes(drawn, PictureType);
        }).AllowAnonymous().WithDisplayName("My Steam items: example");

        endpoints.MapGet(MySteamItemsPaths.PlaceRoute, (string token, HttpContext context, MySteamItemsStore store, MySteamItemsLine line) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (store.Find(token) is not { State: MySteamItemsState.Reading } read)
            {
                return Results.Json(new { isReady = true, place = 0, seconds = 0 });
            }

            var (place, seconds) = line.GetPlace(read);
            return Results.Json(new { isReady = false, place, seconds });
        }).AllowAnonymous().WithDisplayName("My Steam items: place in the line");

        endpoints.MapGet(MySteamItemsPaths.PictureRoute, async (
            string token, HttpContext context, MySteamItemsStore store, MySteamItemsPicture picture, IRateLimitGate limits) =>
        {
            if (store.Find(token)?.Summary is not { Items.Count: > 0 } summary)
            {
                return Results.NotFound();
            }

            var address = context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
            if (!await limits.TryAcquireAsync(RateLimitingPolicyNames.ShareCard, address, context.RequestAborted))
            {
                return Results.StatusCode(StatusCodes.Status429TooManyRequests);
            }

            context.Response.Headers.CacheControl = "private, max-age=3600";
            context.Response.Headers["X-Robots-Tag"] = "noindex";
            return Results.Bytes(await picture.DrawAsync(summary, context.RequestAborted), PictureType);
        }).AllowAnonymous().WithDisplayName("My Steam items: picture");
    }
}
