using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Features.Validation.Counter;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// <c>POST /validation/sign-ups/</c> (task VAL-005): checks the address, drops honeypot hits silently, stores the sign-up
/// with <c>delete_after_utc</c> the configured number of months ahead, counts the event <c>sign-up</c> and answers 204.
/// A repeated address adds no row and no count.
/// </summary>
public static class SignUpEndpoint
{
    public const string Path = "/validation/sign-ups/";

    public const string SignUpEventName = "sign-up";

    public const string HoneypotField = "website";

    public const string RejectionBody = "rejected";

    public static IEndpointRouteBuilder MapValidationSignUps(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<DemandTestOptions>>().Value;
        if (!options.Enabled)
        {
            return endpoints;
        }

        endpoints
            .MapPost(Path, HandleAsync)
            .AllowAnonymous()
            .DisableAntiforgery()
            .RequireRateLimiting(ValidationOptions.RateLimiterPolicyName)
            .CacheOutput(policy => policy.NoCache())
            .WithDisplayName("Validation demand-test sign-up");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        IOptionsMonitor<DemandTestOptions> options,
        ISignUpWriter signUpWriter,
        IValidationEventWriter eventWriter,
        TimeProvider timeProvider)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";

        if (!context.Request.HasFormContentType)
        {
            return Reject();
        }

        var form = await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);
        if (!string.IsNullOrEmpty(form[HoneypotField].ToString()))
        {
            // A filled honeypot is a robot: answer as if it worked and store nothing.
            return Results.NoContent();
        }

        var current = options.CurrentValue;
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);
        var experimentKey = form["experiment"].ToString();
        var armKey = form["arm"].ToString();
        var pageType = form["page-type"].ToString();
        var email = SignUpRequest.NormalizeEmail(form["email"].ToString());

        if (email is null
            || !current.Experiments.TryGetValue(experimentKey, out var experiment)
            || !DemandTestSchedule.IsLive(current, experiment, today)
            || !experiment.Arms.Any(arm => string.Equals(arm.Name, armKey, StringComparison.Ordinal))
            || !ValidationOptionsValidator.IsValidKey(pageType)
            || pageType.Length > SignUpRequest.MaximumPageTypeLength)
        {
            return Reject();
        }

        var choices = form["choices"]
            .Where(choice => choice is not null && experiment.Choices.Contains(choice, StringComparer.Ordinal))
            .Distinct(StringComparer.Ordinal)
            .ToArray();
        var choiceKeys = choices.Length == 0 ? null : string.Join(',', choices);
        if (choiceKeys is not null && choiceKeys.Length > SignUpRequest.MaximumChoiceKeysLength)
        {
            return Reject();
        }

        var request = new SignUpRequest(experimentKey, armKey, email, choiceKeys, pageType);
        var inserted = await signUpWriter.InsertAsync(request, now, now.AddMonths(current.SignUpRetentionMonths), context.RequestAborted).ConfigureAwait(false);
        if (inserted)
        {
            await eventWriter.IncrementAsync(today, experimentKey, armKey, SignUpEventName, context.RequestAborted).ConfigureAwait(false);
        }

        return Results.NoContent();
    }

    private static IResult Reject() =>
        // A body keeps the host from re-executing the empty 400 as an error page.
        Results.Text(RejectionBody, "text/plain", System.Text.Encoding.UTF8, StatusCodes.Status400BadRequest);
}
