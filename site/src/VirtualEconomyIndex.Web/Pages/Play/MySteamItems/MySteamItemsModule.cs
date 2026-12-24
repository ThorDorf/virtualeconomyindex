using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

namespace VirtualEconomyIndex.Web.Pages.Play.MySteamItems;

/// <summary>Registers "My Steam items" and its pictures.</summary>
public sealed class MySteamItemsModule : IFeatureModule, IEndpointModule
{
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
        services.AddSingleton<MySteamItemsLinkKey>();
        services.AddSingleton<MySteamItemsCardCode>();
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

        var pictures = new ShareCardCachePolicy(endpoints.ServiceProvider.GetRequiredService<IOptions<CachingOptions>>().Value.Policies[OutputCachePolicyNames.ShareCard]);
        MapPicture(MySteamItemsPaths.ExamplePicture, isWide: false, ReadExampleAsync);
        MapPicture(MySteamItemsPaths.ExampleLinkPicture, isWide: true, ReadExampleAsync);
        MapPicture(MySteamItemsPaths.PictureRoute, isWide: false, ReadShared);
        MapPicture(MySteamItemsPaths.LinkPictureRoute, isWide: true, ReadShared);

        endpoints.MapGet(MySteamItemsPaths.PlaceRoute, (string token, HttpContext context, MySteamItemsStore store, MySteamItemsLine line) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            if (store.Find(token) is not { State: MySteamItemsState.Reading } read)
            {
                return Results.Json(new { isReady = true, place = 0, seconds = 0 });
            }

            var (place, seconds) = line.GetPlace(read);
            return Results.Json(new { isReady = false, place, seconds, isKnown = read.GameSlugs is not null });
        }).AllowAnonymous().WithDisplayName("My Steam items: place in the line");

        void MapPicture(string route, bool isWide, Func<HttpContext, Task<MySteamItemsCard?>> read) => endpoints
            .MapGet(route, context => AnswerPictureAsync(context, isWide, read))
            .AllowAnonymous()
            .CacheOutput(pictures)
            .WithDisplayName("My Steam items: picture");
    }

    private static Task<MySteamItemsCard?> ReadExampleAsync(HttpContext context) => context.RequestServices
        .GetRequiredService<MySteamItemsExample>()
        .GetAsync(context.RequestServices.GetRequiredService<MySteamItemsPrices>(), context.RequestAborted);

    private static Task<MySteamItemsCard?> ReadShared(HttpContext context) =>
        Task.FromResult(context.RequestServices.GetRequiredService<MySteamItemsCardCode>().Read(context.Request.RouteValues["code"] as string));

    /// <summary>A picture that is already drawn comes from the output cache and does not count against the limit.</summary>
    private static async Task AnswerPictureAsync(HttpContext context, bool isWide, Func<HttpContext, Task<MySteamItemsCard?>> read)
    {
        var services = context.RequestServices;
        if (await read(context) is not { } card)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var address = context.Connection.RemoteIpAddress?.ToString() ?? string.Empty;
        if (!await services.GetRequiredService<IRateLimitGate>().TryAcquireAsync(RateLimitingPolicyNames.ShareCard, address, context.RequestAborted))
        {
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            return;
        }

        var drawn = await services.GetRequiredService<MySteamItemsPicture>().DrawAsync(card, isWide, context.RequestAborted);
        context.Response.Headers["X-Robots-Tag"] = "noindex";
        context.Response.ContentType = isWide ? "image/jpeg" : "image/png";
        await context.Response.Body.WriteAsync(drawn, context.RequestAborted);
    }
}
