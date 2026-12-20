using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.ItemSuggestions;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.ItemSuggestions;

/// <summary>A test-only endpoint that renders <c>_ToolItemInput.cshtml</c> alone, from the query values <c>name</c>, <c>label</c>, <c>value</c>, <c>kind</c> and <c>error</c>.</summary>
public sealed class ToolItemInputTestEndpointModule : IEndpointModule
{
    public const string Path = "/testing/tool-item-input/";
    private const string PartialPath = "/Pages/Tools/Shared/ItemSuggestions/_ToolItemInput.cshtml";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(Path, RenderAsync);
    }

    private static async Task RenderAsync(HttpContext httpContext)
    {
        var query = httpContext.Request.Query;
        var model = new ToolItemInputModel(
            "cs2",
            query["name"].ToString(),
            query["label"].ToString(),
            query.ContainsKey("value") ? query["value"].ToString() : null,
            query.ContainsKey("kind") ? query["kind"].ToString() : ToolItemSuggestionKind.Items,
            query.ContainsKey("error") ? query["error"].ToString() : null);
        var engine = httpContext.RequestServices.GetRequiredService<ICompositeViewEngine>();
        var view = engine.GetView(executingFilePath: null, PartialPath, isMainPage: false).EnsureSuccessful(null).View ?? throw new InvalidOperationException("The partial has no view.");
        var viewData = new ViewDataDictionary<ToolItemInputModel>(new EmptyModelMetadataProvider(), new ModelStateDictionary()) { Model = model };
        var tempData = new TempDataDictionary(httpContext, httpContext.RequestServices.GetRequiredService<ITempDataProvider>());
        await using var writer = new StringWriter();
        var viewContext = new ViewContext(
            new ActionContext(httpContext, new RouteData(), new ActionDescriptor()),
            view,
            viewData,
            tempData,
            writer,
            new HtmlHelperOptions());
        await view.RenderAsync(viewContext);
        httpContext.Response.ContentType = "text/html; charset=utf-8";
        await httpContext.Response.WriteAsync("<!DOCTYPE html><html><body>" + writer + "</body></html>");
    }
}
