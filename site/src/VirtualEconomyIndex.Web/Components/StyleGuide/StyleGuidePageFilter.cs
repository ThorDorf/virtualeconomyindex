using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Components.StyleGuide;

/// <summary>
/// Answers 404 unless <see cref="StyleGuideOptions.Enabled"/> is true; otherwise fixes the display clock at
/// <see cref="FixedUtcNow"/>, asks for <c>noindex, nofollow</c> and hides advertising.
/// </summary>
public sealed class StyleGuidePageFilter : IAsyncPageFilter
{
    /// <summary>The clock of every example: 16 Dec 2026, 14:05 UTC (design document section 10.1).</summary>
    public static readonly DateTimeOffset FixedUtcNow = new(2026, 12, 16, 14, 5, 0, TimeSpan.Zero);

    public const string RobotsDirective = "noindex, nofollow";

    private readonly IOptions<StyleGuideOptions> options;

    public StyleGuidePageFilter(IOptions<StyleGuideOptions> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        this.options = options;
    }

    public Task OnPageHandlerSelectionAsync(PageHandlerSelectedContext context)
    {
        return Task.CompletedTask;
    }

    public async Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(next);

        if (!options.Value.Enabled)
        {
            context.Result = new NotFoundResult();
            return;
        }

        context.HttpContext.Items[DisplayClock.FixedUtcNowItemKey] = FixedUtcNow;
        if (context.HandlerInstance is PageModel pageModel)
        {
            pageModel.ViewData[LayoutViewDataKeys.RobotsDirective] = RobotsDirective;
            pageModel.ViewData[LayoutViewDataKeys.HideAdvertising] = true;
        }

        await next();
    }
}
