using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Tests.Seo.IndexStates;

/// <summary>
/// A test-only stand-in for public Razor pages, found by module discovery (no item page exists yet and the test project
/// does not compile Razor). Each endpoint runs the real <see cref="IndexStatePageFilter"/> around a <see cref="PageResult"/>
/// and writes a 200 page unless the filter replaced the result.
/// </summary>
public sealed class IndexStatesTestEndpointModule : IEndpointModule
{
    public const string HiddenPath = "/testing/index-states/hidden/";
    public const string NoIndexPath = "/testing/index-states/noindex/";
    public const string IndexablePath = "/testing/index-states/indexable/";

    private sealed class TestPage : PublicPageModel;

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(HiddenPath, httpContext => RenderAsync(httpContext, IndexState.Hidden));
        endpoints.MapGet(NoIndexPath, httpContext => RenderAsync(httpContext, IndexState.NoIndex));
        endpoints.MapGet(IndexablePath, httpContext => RenderAsync(httpContext, IndexState.Indexable));
    }

    private static async Task RenderAsync(HttpContext httpContext, IndexState state)
    {
        var page = new TestPage();
        page.Metadata.IndexState = state;

        var pageContext = new PageContext(new ActionContext(httpContext, new RouteData(), new CompiledPageActionDescriptor()));
        var executing = new PageHandlerExecutingContext(pageContext, [], null!, new Dictionary<string, object?>(), page);
        var executed = new PageHandlerExecutedContext(pageContext, [], null!, page) { Result = new PageResult() };

        await new IndexStatePageFilter().OnPageHandlerExecutionAsync(executing, () => Task.FromResult(executed));

        if (executed.Result is NotFoundResult)
        {
            httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        httpContext.Response.ContentType = "text/html; charset=utf-8";
        await httpContext.Response.WriteAsync("<!DOCTYPE html><html><body>page</body></html>");
    }
}
