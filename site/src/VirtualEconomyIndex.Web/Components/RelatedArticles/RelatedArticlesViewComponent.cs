using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;
using VirtualEconomyIndex.Web.Pages.Learn.Articles;

namespace VirtualEconomyIndex.Web.Components.RelatedArticles;

/// <summary>
/// The articles about the page it is placed on, by the path of the request. Prints nothing when none is configured or
/// published. A failed read costs the row and never the page.
/// </summary>
public sealed partial class RelatedArticlesViewComponent(
    IEditorialShowcaseBuilder showcaseBuilder,
    IOptions<RelatedArticlesOptions> options,
    ILogger<RelatedArticlesViewComponent> logger) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var path = HttpContext.Request.Path.Value ?? string.Empty;
        if (!options.Value.Pages.TryGetValue(path, out var articleSlugs) || articleSlugs.Count == 0)
        {
            return Content(string.Empty);
        }

        try
        {
            var tiles = await showcaseBuilder.BuildTilesAsync(articleSlugs.Select(LearnPaths.Article), HttpContext.RequestAborted);
            return tiles.Count == 0 ? Content(string.Empty) : View("~/Components/RelatedArticles/Default.cshtml", tiles);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogFailure(exception, path);
            return Content(string.Empty);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The articles about {Path} could not be read; the page is shown without them.")]
    private partial void LogFailure(Exception exception, string path);
}
