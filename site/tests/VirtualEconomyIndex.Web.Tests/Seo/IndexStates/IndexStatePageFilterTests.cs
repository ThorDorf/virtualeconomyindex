using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Tests.Seo.IndexStates;

public sealed class IndexStatePageFilterTests
{
    private sealed class TestPage : PublicPageModel;

    private sealed class PlainPage : PageModel;

    /// <summary>Runs the filter around a handler that produced <paramref name="handlerResult"/> and returns the result afterwards.</summary>
    private static async Task<IActionResult?> RunAsync(object handlerInstance, IActionResult? handlerResult)
    {
        var pageContext = new PageContext(new ActionContext(new DefaultHttpContext(), new RouteData(), new CompiledPageActionDescriptor()));
        var executing = new PageHandlerExecutingContext(pageContext, [], null!, new Dictionary<string, object?>(), handlerInstance);
        PageHandlerExecutedContext? executed = null;

        await new IndexStatePageFilter().OnPageHandlerExecutionAsync(executing, () =>
        {
            executed = new PageHandlerExecutedContext(pageContext, [], null!, handlerInstance) { Result = handlerResult };
            return Task.FromResult(executed);
        });

        return executed!.Result;
    }

    private static TestPage PageWith(IndexState state)
    {
        var page = new TestPage();
        page.Metadata.IndexState = state;
        return page;
    }

    [Fact]
    public async Task Hidden_replaces_a_page_result_with_not_found()
    {
        var result = await RunAsync(PageWith(IndexState.Hidden), new PageResult());

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Hidden_replaces_a_missing_result_with_not_found()
    {
        var result = await RunAsync(PageWith(IndexState.Hidden), null);

        Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData(IndexState.NoIndex)]
    [InlineData(IndexState.Indexable)]
    public async Task Other_states_keep_the_page_result(IndexState state)
    {
        var pageResult = new PageResult();

        var result = await RunAsync(PageWith(state), pageResult);

        Assert.Same(pageResult, result);
    }

    [Theory]
    [InlineData(IndexState.NoIndex)]
    [InlineData(IndexState.Indexable)]
    public async Task Other_states_keep_a_missing_result(IndexState state)
    {
        Assert.Null(await RunAsync(PageWith(state), null));
    }

    [Fact]
    public async Task A_redirect_from_the_handler_is_not_changed()
    {
        var redirect = new RedirectResult("/elsewhere/");

        var result = await RunAsync(PageWith(IndexState.Hidden), redirect);

        Assert.Same(redirect, result);
    }

    [Fact]
    public async Task A_page_model_that_is_not_a_public_page_model_is_not_touched()
    {
        var pageResult = new PageResult();

        var result = await RunAsync(new PlainPage(), pageResult);

        Assert.Same(pageResult, result);
    }
}
