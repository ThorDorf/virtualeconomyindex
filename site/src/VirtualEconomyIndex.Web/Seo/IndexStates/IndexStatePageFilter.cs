using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.IndexStates;

/// <summary>
/// Turns the index state of a public page into the HTTP status (decision SEO-2): <see cref="IndexState.Hidden"/> is a 404.
/// <see cref="IndexState.NoIndex"/> and <see cref="IndexState.Indexable"/> keep the page result; the robots meta text is rendered by the head.
/// </summary>
public sealed class IndexStatePageFilter : IAsyncPageFilter
{
    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context) => Task.CompletedTask;

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        var executedContext = await next();

        if (executedContext.Exception is not null && !executedContext.ExceptionHandled)
        {
            return;
        }

        if (executedContext.HandlerInstance is not PublicPageModel pageModel)
        {
            return;
        }

        if (executedContext.Result is not null and not PageResult)
        {
            return;
        }

        if (pageModel.Metadata.IndexState == IndexState.Hidden)
        {
            executedContext.Result = new NotFoundResult();
        }
    }
}
