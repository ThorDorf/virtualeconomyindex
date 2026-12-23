using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Features.SecurityHeaders;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Headers;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>
/// The price and index charts other sites show in a frame, and the section of our pages that offers them (tasks API-030, API-032
/// and API-033). They live in the web project because they share its formatter, colours and page texts.
/// </summary>
public sealed class EmbedModule : IFeatureModule, IEndpointModule
{
    public const string RobotsHeaderName = "X-Robots-Tag";

    private const string HtmlContentType = "text/html; charset=utf-8";

    public void Register(IServiceCollection services, IConfiguration configuration, IHostEnvironment environment)
    {
        services
            .AddOptions<EmbedOptions>()
            .Bind(configuration.GetSection(EmbedOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();
        services.AddScoped<EmbedLinks>();
        services.AddScoped<EmbedCitation>();
        services.AddScoped<EmbedChartFactory>();
        services.AddScoped<EmbedDocument>();
        services.AddScoped<IPageSection<ItemPageContext>, ItemEmbedSection>();
        services.AddScoped<IPageSection<CasePageContext>, CaseEmbedSection>();
        services.AddScoped<IPageSection<IndexPageContext>, IndexEmbedSection>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (!endpoints.ServiceProvider.GetRequiredService<IOptions<EmbedOptions>>().Value.Enabled)
        {
            return;
        }

        Map(endpoints, EmbedLinks.ItemRoute, OutputCachePolicyNames.ItemPage, (string gameSlug, string itemSlug, HttpContext context, EmbedChartFactory factory) =>
            AnswerAsync(context, parameters => factory.ForItemAsync(gameSlug, itemSlug, parameters, context.RequestAborted)));
        Map(endpoints, EmbedLinks.IndexRoute, OutputCachePolicyNames.Index, (string indexSlug, HttpContext context, EmbedChartFactory factory) =>
            AnswerAsync(context, parameters => factory.ForIndexAsync(indexSlug, parameters, context.RequestAborted)));
    }

    private static void Map(IEndpointRouteBuilder endpoints, string route, string cachePolicyName, Delegate handler) => endpoints
        .MapGet(route, handler)
        .AllowAnonymous()
        .CacheOutput(new EmbedCachePolicy(endpoints.ServiceProvider.GetRequiredService<IOptions<CachingOptions>>().Value.Policies[cachePolicyName]))
        .WithMetadata(new ContentSecurityPolicyMetadata(EmbedDocument.ContentSecurityPolicy))
        .WithDisplayName("Embedded chart");

    private static async Task<IResult> AnswerAsync(HttpContext context, Func<EmbedParameters, Task<EmbedChart?>> read)
    {
        var parameters = EmbedParameters.Parse(context.Request.Query);
        var chart = await read(parameters);
        var document = context.RequestServices.GetRequiredService<EmbedDocument>();
        context.Response.Headers[RobotsHeaderName] = "noindex";
        if (chart is null)
        {
            return Results.Text(document.RenderNotFound(parameters.Theme), HtmlContentType, statusCode: StatusCodes.Status404NotFound);
        }

        if (context.Features.Get<IOutputCacheFeature>()?.Context.Tags is { } tags)
        {
            foreach (var tag in chart.CacheTags)
            {
                tags.Add(tag);
            }
        }

        context.Response.Headers.CacheControl = context.RequestServices.GetRequiredService<ICacheControlHeaderBuilder>().Build(chart.CachePolicyName);
        return Results.Text(document.Render(chart, parameters.Theme), HtmlContentType);
    }
}
