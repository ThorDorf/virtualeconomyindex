using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Domain.Distribution;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Accounts.Newsletter;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Head;
using VirtualEconomyIndex.Web.Pages.Owner.Status;

namespace VirtualEconomyIndex.Web.Pages.Owner.WeeklyEmail;

/// <summary><c>/owner/weekly-email/</c>: the newest weekly email and the owner's yes or no. Opened by the cookie of <c>/owner/status/</c>; 404 while the weekly email is switched off or no owner key is set.</summary>
public sealed class IndexModel(
    WeeklyEmailEditor editor,
    OwnerKeyCookie ownerKeyCookie,
    IOptions<OwnerStatusOptions> ownerOptions,
    IConfiguration configuration,
    TimeProvider timeProvider,
    IStringLocalizer<IndexModel> text) : PublicPageModel
{
    public const string PagePath = "/owner/weekly-email/";

    private const string TimeFormat = "d MMM, HH:mm 'UTC'";

    public bool IsSignedIn => ownerKeyCookie.IsValid(Request.Cookies[ownerOptions.Value.CookieName]);

    public NewsletterIssue? Issue { get; private set; }

    public int ReaderCount { get; private set; }

    public string? NoticeName { get; private set; }

    public string OwnerAddress => editor.OwnerAddress;

    public string StateText => Issue is null
        ? string.Empty
        : text["State." + Issue.State, Issue.State == NewsletterIssueState.Sent ? Issue.DeliveredCount ?? 0 : editor.SendAtUtc(Issue).ToString(TimeFormat, CultureInfo.InvariantCulture)].Value;

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!NewsletterOptions.IsOn(configuration) || string.IsNullOrEmpty(ownerOptions.Value.Key))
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

    public Task OnGetAsync(CancellationToken cancellationToken) => LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync([FromForm(Name = "action")] string? action, CancellationToken cancellationToken)
    {
        if (!IsSignedIn)
        {
            return NotFound();
        }

        var issue = await editor.FindNewestAsync(cancellationToken);
        switch (action)
        {
            case "write":
                NoticeName = await editor.WriteAsync(DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime), cancellationToken) is null ? "NothingToSay" : null;
                break;
            case "example" when issue is not null:
                await editor.SendExampleAsync(issue, cancellationToken);
                NoticeName = "ExampleSent";
                break;
            case "approve" when issue is { State: NewsletterIssueState.Draft }:
                await editor.SetStateAsync(issue, NewsletterIssueState.Approved, cancellationToken);
                break;
            case "cancel" when issue is { State: NewsletterIssueState.Draft }:
                await editor.SetStateAsync(issue, NewsletterIssueState.Cancelled, cancellationToken);
                break;
            default:
                return BadRequest();
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (IsSignedIn)
        {
            Issue = await editor.FindNewestAsync(cancellationToken);
            ReaderCount = await editor.CountReadersAsync(cancellationToken);
        }
    }
}
