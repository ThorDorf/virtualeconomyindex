using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Features.Analytics.MorningEmail;
using VirtualEconomyIndex.Web.Pages.Owner.Status;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Head;

namespace VirtualEconomyIndex.Web.Pages.Owner.Visitors;

/// <summary><c>/owner/visitors/</c>: who visits, where they come from and what they do, and the address of the morning email. Opened by the cookie of <c>/owner/status/</c>; 404 while no owner key is set.</summary>
public sealed class IndexModel(
    VisitorReportReader reader,
    VisitorReportComposer composer,
    MorningEmailAddressStore addressStore,
    MorningEmailSender sender,
    OwnerKeyCookie ownerKeyCookie,
    IOptions<OwnerStatusOptions> ownerOptions,
    IOptions<VisitorOptions> visitorOptions,
    TimeProvider timeProvider,
    IStringLocalizer<IndexModel> text) : PublicPageModel
{
    public const string PagePath = "/owner/visitors/";

    private const int DaysInWeek = 7;

    [FromQuery(Name = "period")]
    public VisitorPeriod Period { get; set; } = VisitorPeriod.Today;

    public bool IsSignedIn => ownerKeyCookie.IsValid(Request.Cookies[ownerOptions.Value.CookieName]);

    /// <summary>The visitors of the period; null without a sign-in.</summary>
    public VisitorReport? Report { get; private set; }

    public VisitorReportComposer Composer => composer;

    /// <summary>The visits of the last days, for the graph.</summary>
    public IReadOnlyList<VisitDay> Days { get; private set; } = [];

    public DateOnly ComparableFrom => visitorOptions.Value.ComparableFrom;

    public string? Address { get; private set; }

    public string? NoticeName { get; private set; }

    private (DateOnly First, DateOnly Last) ShownDays => Period switch
    {
        VisitorPeriod.Today => (Today, Today),
        VisitorPeriod.Week => (Today.AddDays(1 - DaysInWeek), Today),
        _ => (Today.AddDays(-1), Today.AddDays(-1)),
    };

    private DateOnly Today => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (string.IsNullOrEmpty(ownerOptions.Value.Key))
        {
            context.Result = NotFound();
            return;
        }

        Response.OnStarting(static state =>
        {
            ((HttpResponse)state).Headers[HeaderNames.CacheControl] = "private, no-store";
            return Task.CompletedTask;
        }, Response);
        Metadata.Title = text["Title"].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = IndexState.NoIndex;
        Metadata.RobotsDirectiveOverride = RobotsDirectiveResolver.NoIndexNoFollowDirective;
        base.OnPageHandlerExecuting(context);
    }

    public bool IsInPeriod(DateOnly day) => day >= ShownDays.First && day <= ShownDays.Last;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!IsSignedIn)
        {
            return Redirect(OwnerNavigation.StatusPath);
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromForm(Name = "action")] string? action, [FromForm(Name = "address")] string? address, CancellationToken cancellationToken)
    {
        if (!IsSignedIn)
        {
            return NotFound();
        }

        switch (action)
        {
            case "save" when !string.IsNullOrWhiteSpace(address) && new EmailAddressAttribute().IsValid(address.Trim()):
                await addressStore.WriteAsync(address.Trim(), cancellationToken);
                await sender.SendNowAsync(Today.AddDays(-1), cancellationToken);
                NoticeName = "Saved";
                break;
            case "save":
                NoticeName = "NotAnAddress";
                break;
            case "stop":
                await addressStore.WriteAsync(null, cancellationToken);
                NoticeName = "Stopped";
                break;
            default:
                return BadRequest();
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        OwnVisitCookie.Set(Response);
        var (firstDay, lastDay) = ShownDays;
        Report = await reader.ReadAsync(firstDay, lastDay, cancellationToken);
        Days = await reader.ReadDaysAsync(Today.AddDays(1 - visitorOptions.Value.GraphDays), Today, cancellationToken);
        Address = await addressStore.ReadAsync(cancellationToken);
    }
}
