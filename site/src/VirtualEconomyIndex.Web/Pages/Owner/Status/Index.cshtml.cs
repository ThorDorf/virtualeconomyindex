using System.Globalization;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Api.Keys;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Features.RateLimiting;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Head;
using VirtualEconomyIndex.Worker.Scheduling.Running;

namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>
/// <c>/owner/status/</c> (decision HOST-7, architecture section 9.7). Protected by <c>Owner:Key</c>, not by an account:
/// with no key configured the page is 404; without a valid <c>owner-key</c> cookie it shows one password field. Every
/// response is <c>noindex, nofollow</c> and <c>private, no-store</c>. The anti-forgery token of the POST is validated in
/// <see cref="OnPostAsync"/> after the key check instead of by the global filter, so that with no key configured a POST
/// is 404 like every other request.
/// </summary>
[IgnoreAntiforgeryToken]
public sealed class IndexModel : PublicPageModel
{
    public const string Path = "/owner/status/";

    public const string RobotsHeaderName = "X-Robots-Tag";

    private readonly IOwnerStatusReader reader;
    private readonly IAntiforgery antiforgery;
    private readonly OwnerKeyCookie ownerKeyCookie;
    private readonly IRateLimitGate rateLimitGate;
    private readonly IOptions<OwnerStatusOptions> options;
    private readonly IOptions<JobRunnerOptions> jobRunnerOptions;
    private readonly IOptions<RateLimitingOptions> rateLimitingOptions;
    private readonly IOptions<ApiKeyOptions> keyOptions;
    private readonly IStringLocalizer<IndexModel> text;

    public IndexModel(
        IOwnerStatusReader reader,
        IAntiforgery antiforgery,
        OwnerKeyCookie ownerKeyCookie,
        IRateLimitGate rateLimitGate,
        IOptions<OwnerStatusOptions> options,
        IOptions<JobRunnerOptions> jobRunnerOptions,
        IOptions<RateLimitingOptions> rateLimitingOptions,
        IOptions<ApiKeyOptions> keyOptions,
        IStringLocalizer<IndexModel> text)
    {
        this.reader = reader;
        this.antiforgery = antiforgery;
        this.ownerKeyCookie = ownerKeyCookie;
        this.rateLimitGate = rateLimitGate;
        this.options = options;
        this.jobRunnerOptions = jobRunnerOptions;
        this.rateLimitingOptions = rateLimitingOptions;
        this.keyOptions = keyOptions;
        this.text = text;
    }

    public ApiKeyOptions KeyLimits => keyOptions.Value;

    /// <summary>The number of days the page views and the clicks cover.</summary>
    public int PageViewDays => options.Value.PageViewDays;

    /// <summary>True when the request carries a valid <c>owner-key</c> cookie and <see cref="Report"/> is filled.</summary>
    public bool IsSignedIn { get; private set; }

    /// <summary>True when the last POST carried a wrong key.</summary>
    public bool KeyRejected { get; private set; }

    public OwnerStatusReport? Report { get; private set; }

    public OwnerStatusEvaluator Evaluator { get; private set; } = null!;

    public override void OnPageHandlerExecuting(PageHandlerExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        // Set when the response starts, so that nothing written later (the anti-forgery token writes its own
        // Cache-Control) can replace these two headers.
        Response.OnStarting(static state =>
        {
            var response = (HttpResponse)state;
            response.Headers[HeaderNames.CacheControl] = "private, no-store";
            response.Headers[RobotsHeaderName] = RobotsDirectiveResolver.NoIndexNoFollowDirective;
            return Task.CompletedTask;
        }, Response);

        Metadata.Title = text["Title"].Value;
        Metadata.CanonicalPath = Path;
        Metadata.IndexState = IndexState.NoIndex;
        Metadata.RobotsDirectiveOverride = RobotsDirectiveResolver.NoIndexNoFollowDirective;
        ViewData["Title"] = Metadata.Title;
        ViewData["RobotsDirective"] = RobotsDirectiveResolver.NoIndexNoFollowDirective;
        base.OnPageHandlerExecuting(context);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(options.Value.Key))
        {
            return NotConfigured();
        }

        if (!ownerKeyCookie.IsValid(Request.Cookies[options.Value.CookieName]))
        {
            return Page();
        }

        OwnVisitCookie.Set(Response);
        await LoadReportAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromForm(Name = "key")] string? key, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(options.Value.Key))
        {
            return NotConfigured();
        }

        if (!await antiforgery.IsRequestValidAsync(HttpContext))
        {
            return new BadRequestResult();
        }

        // Every attempt counts, so that guessing is stopped whatever the guess is.
        if (!await rateLimitGate.TryAcquireAsync(RateLimitingPolicyNames.SignIn, RateLimitPartitionKeys.ForAddress(HttpContext), cancellationToken))
        {
            Response.Headers[HeaderNames.RetryAfter] = rateLimitingOptions.Value.Get(RateLimitingPolicyNames.SignIn).WindowSeconds.ToString(CultureInfo.InvariantCulture);

            // The host re-executes empty error responses at /errors/{0}/; the rejection must keep its 429 status.
            var statusCodePages = HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IStatusCodePagesFeature>();
            if (statusCodePages is not null)
            {
                statusCodePages.Enabled = false;
            }

            return new StatusCodeResult(StatusCodes.Status429TooManyRequests);
        }

        if (!ownerKeyCookie.IsKeyAccepted(key))
        {
            KeyRejected = true;
            return Page();
        }

        Response.Cookies.Append(
            options.Value.CookieName,
            OwnerKeyCookie.CreateValue(options.Value.Key),
            new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Strict,
                Path = options.Value.CookiePath,
                MaxAge = options.Value.CookieLifetime,
            });
        Response.Headers[HeaderNames.Location] = Visitors.IndexModel.PagePath;
        return new StatusCodeResult(StatusCodes.Status303SeeOther);
    }

    /// <summary>A time in Coordinated Universal Time, or the text for "never".</summary>
    public string FormatTime(DateTime? valueUtc) =>
        valueUtc is { } value ? Format("TimeFormat", value.ToUniversalTime()) : text["Never"].Value;

    public string FormatDate(DateOnly date) => date.ToString("O", CultureInfo.InvariantCulture);

    public string FormatNumber(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    public string FormatRatio(double? value) =>
        value is { } ratio ? ratio.ToString("0.0", CultureInfo.InvariantCulture) : text["NotAvailable"].Value;

    public string FormatPercent(double? value) =>
        value is { } percent ? Format("PercentFormat", percent) : text["NotAvailable"].Value;

    public string FormatMegabytes(long bytes) => Format("MegabytesFormat", bytes / (1024.0 * 1024.0));

    public string FormatMilliseconds(double milliseconds) => Format("MillisecondsFormat", milliseconds);

    public string FormatDuration(DateTime? startedAtUtc, DateTime? finishedAtUtc) =>
        startedAtUtc is { } started && finishedAtUtc is { } finished
            ? Format("MillisecondsFormat", Math.Max(0, (finished - started).TotalMilliseconds))
            : text["NotAvailable"].Value;

    public string LevelLabel(StatusLevel level) => text["Level" + level].Value;

    public string Truncate(string? value, bool isExceptionText)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        var limit = isExceptionText ? options.Value.ExceptionTextMaximumLength : options.Value.MessageMaximumLength;
        return value.Length <= limit ? value : string.Concat(value.AsSpan(0, limit), text["Truncated"].Value);
    }

    private string Format(string name, object argument) =>
        string.Format(CultureInfo.InvariantCulture, text[name].Value, argument);

    private async Task LoadReportAsync(CancellationToken cancellationToken)
    {
        Evaluator = new OwnerStatusEvaluator(options.Value, jobRunnerOptions.Value.CallIntervalSeconds);
        Report = await reader.ReadAsync(cancellationToken);
        IsSignedIn = true;
    }

    /// <summary>A 404 that is not a <see cref="NotFoundResult"/>, which the cache header filter would make cacheable.</summary>
    private static StatusCodeResult NotConfigured() => new(StatusCodes.Status404NotFound);
}
