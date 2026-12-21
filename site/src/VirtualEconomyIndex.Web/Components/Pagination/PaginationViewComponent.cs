using System.Globalization;
using System.Net;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Components.Pagination;

/// <summary>
/// Page links for a list (design document section 4.3, decision URL-4). The server computes every link, so the
/// component works without JavaScript; the style sheet hides the page numbers below 48 rem.
/// </summary>
public sealed class PaginationViewComponent : ViewComponent
{
    private readonly IStringLocalizer<PaginationViewComponent> localizer;
    private readonly IDisplayFormatter formatter;

    public PaginationViewComponent(IStringLocalizer<PaginationViewComponent> localizer, IDisplayFormatter formatter)
    {
        this.localizer = localizer ?? throw new ArgumentNullException(nameof(localizer));
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
    }

    /// <summary>Renders the bar; one page or none renders nothing.</summary>
    /// <param name="currentPage">The page being shown, from 1. Required.</param>
    /// <param name="totalPages">The number of pages. Required.</param>
    /// <param name="baseUrl">The URL of page 1, with any query string the other pages keep. Required.</param>
    /// <param name="pageSize">The number of rows on one page.</param>
    public IViewComponentResult Invoke(int currentPage, int totalPages, string baseUrl, int pageSize = 50)
    {
        var model = new PaginationModel(currentPage, totalPages, baseUrl, pageSize);
        var entries = PaginationBuilder.Build(model);

        if (entries.Count == 0)
        {
            return Content(string.Empty);
        }

        var status = new HtmlString(string.Format(
            CultureInfo.InvariantCulture,
            localizer["StatusFormat"].Value,
            NumericHtml(currentPage),
            NumericHtml(totalPages)));

        var viewEntries = entries
            .Select(entry => new PaginationViewEntry(
                entry.Kind,
                entry.Kind == PaginationEntryKind.Page ? formatter.FormatCount(entry.PageNumber, CountContext.Table) : string.Empty,
                entry.Url,
                entry.IsCurrent))
            .ToList();

        var viewModel = new PaginationViewModel(
            localizer["NavigationLabel"].Value,
            localizer["PreviousLabel"].Value,
            localizer["NextLabel"].Value,
            localizer["EllipsisLabel"].Value,
            status,
            viewEntries);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/Pagination/Default.cshtml", viewModel);
    }

    private string NumericHtml(int number)
    {
        return $"<span class=\"numeric\">{WebUtility.HtmlEncode(formatter.FormatCount(number, CountContext.Table))}</span>";
    }
}
