using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Features.Validation.Counter;

namespace VirtualEconomyIndex.Web.Features.Validation.DemandTest;

/// <summary>
/// <c>POST /validation/sign-ups/</c> (task VAL-005): stores one address for one demand test and counts the event
/// <c>sign-up</c>. A filled honeypot is answered 204 and ignored; an unknown experiment, arm, slot or choice, a closed
/// experiment or a bad address is 400 with a short body; a repeat of an address is 204 and adds neither a row nor a count.
/// </summary>
public static partial class DemandTestSignUpEndpoint
{
    public const string Path = "/validation/sign-ups/";

    public const string SignUpEventName = "sign-up";

    public const string RejectionBody = "rejected";

    public const int MaximumEmailLength = 256;

    public static IEndpointRouteBuilder MapDemandTestSignUps(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var options = endpoints.ServiceProvider.GetRequiredService<IOptions<ValidationOptions>>().Value;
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

    /// <summary>Trims and lower-cases the address; <c>null</c> when it is not a plausible address (one at sign, a dotted domain, no spaces).</summary>
    public static string? NormalizeEmail(string? value)
    {
        var trimmed = value?.Trim();
        if (string.IsNullOrEmpty(trimmed) || trimmed.Length > MaximumEmailLength || !EmailPattern().IsMatch(trimmed))
        {
            return null;
        }

        return trimmed.ToLowerInvariant();
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        IOptions<ValidationOptions> validationOptions,
        IOptions<DemandTestContentOptions> contentOptions,
        IOptions<DemandTestOptions> demandTestOptions,
        IDemandTestSignUpWriter signUpWriter,
        IValidationEventWriter eventWriter,
        TimeProvider timeProvider)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";
        var settings = demandTestOptions.Value;
        if (context.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySizeFeature)
        {
            bodySizeFeature.MaxRequestBodySize = settings.MaximumBodyBytes;
        }

        if (!context.Request.HasFormContentType)
        {
            return Rejected();
        }

        IFormCollection form;
        try
        {
            form = await context.Request.ReadFormAsync(context.RequestAborted).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is InvalidDataException or BadHttpRequestException or IOException)
        {
            return Rejected();
        }

        if (!string.IsNullOrEmpty(form[DemandTestFormModel.HoneypotField].ToString()))
        {
            return Results.NoContent();
        }

        var experimentKey = Single(form, DemandTestFormModel.ExperimentKeyField);
        var armKey = Single(form, DemandTestFormModel.ArmKeyField);
        var slotName = Single(form, DemandTestFormModel.SlotNameField);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var content = contentOptions.Value;
        if (!ExperimentRegistry.IsAllowed(validationOptions.Value, new ValidationEventRequest(experimentKey, armKey, SignUpEventName), DateOnly.FromDateTime(now))
            || slotName is null
            || !content.Slots.TryGetValue(slotName, out var slotExperiments)
            || !slotExperiments.Contains(experimentKey!, StringComparer.Ordinal)
            || !content.Experiments.TryGetValue(experimentKey!, out var experimentContent))
        {
            return Rejected();
        }

        var normalizedEmail = NormalizeEmail(Single(form, DemandTestFormModel.EmailField));
        if (normalizedEmail is null)
        {
            return Rejected();
        }

        var ticked = form[DemandTestFormModel.ChoicesField].Where(value => !string.IsNullOrEmpty(value)).Select(value => value!).ToList();
        if (ticked.Any(choice => !experimentContent.Choices.Contains(choice, StringComparer.Ordinal)))
        {
            return Rejected();
        }

        var choiceKeys = experimentContent.Choices.Where(ticked.Contains).ToList();
        var record = new DemandTestSignUpRecord(
            experimentKey!,
            armKey!,
            normalizedEmail,
            choiceKeys.Count == 0 ? null : string.Join(',', choiceKeys),
            slotName,
            now,
            now.AddMonths(settings.RetentionMonths));
        if (await signUpWriter.TryInsertAsync(record, context.RequestAborted).ConfigureAwait(false))
        {
            await eventWriter.IncrementAsync(DateOnly.FromDateTime(now), experimentKey!, armKey!, SignUpEventName, context.RequestAborted).ConfigureAwait(false);
        }

        return Results.NoContent();
    }

    /// <summary>The value of a field that was sent exactly once, or <c>null</c>.</summary>
    private static string? Single(IFormCollection form, string name) =>
        form.TryGetValue(name, out var values) && values.Count == 1 ? values[0] : null;

    // A body keeps the host from re-executing an empty 400 as an error page (see the counter endpoint).
    private static IResult Rejected() =>
        Results.Text(RejectionBody, "text/plain", System.Text.Encoding.UTF8, StatusCodes.Status400BadRequest);

    [GeneratedRegex("^[^@\\s]+@[^@\\s.]+(\\.[^@\\s.]+)+$", RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 250)]
    private static partial Regex EmailPattern();
}
