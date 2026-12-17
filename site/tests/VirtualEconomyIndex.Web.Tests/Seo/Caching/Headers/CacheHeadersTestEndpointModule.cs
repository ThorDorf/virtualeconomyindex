using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Caching.Headers;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Headers;

/// <summary>
/// A test-only stand-in for a public Razor page, found by module discovery (no Razor page exists yet, and the test
/// project does not compile Razor). The endpoint carries <c>[OutputCache(PolicyName = "ItemPage")]</c> as a Razor page
/// would, fills <see cref="PageMetadata.ContentModifiedAtUtc"/>, runs <see cref="CacheHeaderPageFilter"/> around a
/// <see cref="PageResult"/> and writes HTML that shows the content modified time in a <c>&lt;time&gt;</c> element.
/// </summary>
public sealed class CacheHeadersTestEndpointModule : IEndpointModule
{
    public const string PagePath = "/testing/cache-headers/item-page/";

    public static readonly DateTime ContentModifiedAtUtc = new(2026, 12, 16, 4, 5, 6, DateTimeKind.Utc);

    private sealed class TestItemPage : PublicPageModel;

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints
            .MapGet(PagePath, RenderAsync)
            .WithMetadata(new OutputCacheAttribute { PolicyName = OutputCachePolicyNames.ItemPage });
    }

    private static async Task RenderAsync(HttpContext httpContext)
    {
        var page = new TestItemPage();
        page.Metadata.ContentModifiedAtUtc = ContentModifiedAtUtc;
        page.Metadata.CacheTags.Add("item:cache-headers-test");

        var formatter = httpContext.RequestServices.GetRequiredService<IDisplayFormatter>();
        var modified = new DateTimeOffset(page.Metadata.ContentModifiedAtUtc.Value, TimeSpan.Zero);
        var html =
            "<!DOCTYPE html><html><body><p>Daily data updated <time datetime=\""
            + formatter.FormatIsoDateTime(modified)
            + "\">"
            + formatter.FormatDateTime(modified)
            + "</time></p></body></html>";

        var filter = ActivatorUtilities.CreateInstance<CacheHeaderPageFilter>(httpContext.RequestServices);
        var actionContext = new ActionContext(httpContext, new RouteData(), new ActionDescriptor());
        var executing = new ResultExecutingContext(actionContext, [], new PageResult(), page);
        await filter.OnResultExecutionAsync(executing, async () =>
        {
            httpContext.Response.ContentType = "text/html; charset=utf-8";
            await httpContext.Response.WriteAsync(html);
            return new ResultExecutedContext(actionContext, [], executing.Result, page);
        });
    }
}
