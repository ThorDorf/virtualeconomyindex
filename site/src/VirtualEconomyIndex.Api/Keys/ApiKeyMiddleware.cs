using System.Globalization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Api.Composition;

namespace VirtualEconomyIndex.Api.Keys;

/// <summary>
/// Reads the key of a request and counts the request, before the rate limiter and the output cache, so that answers from the cache count.
/// A key that does not exist is refused: falling back to the limit without a key would hide the mistake from its owner.
/// </summary>
public sealed partial class ApiKeyMiddleware(
    RequestDelegate next,
    ApiKeyDirectory directory,
    ApiUsageCounters counters,
    IOptions<ApiKeyOptions> options,
    ApiAnswers answers,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<ApiKeyMiddleware> logger)
{
    private const string Scheme = "Bearer ";

    /// <summary>What stands in place of a key in the examples of the documentation.</summary>
    private const string Placeholder = "YOUR_KEY";

    private const string ReadMethods = "GET, HEAD, OPTIONS";
    private const string PreflightSeconds = "86400";

    /// <summary>The page with the key, which belongs to the web project.</summary>
    private const string KeyPage = "/account/api-keys/";

    private static readonly object TicketItem = new();

    /// <summary>The ticket of this request, or null for a request outside the data interface.</summary>
    public static ApiUsageTicket? Ticket(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        return httpContext.Items[TicketItem] as ApiUsageTicket;
    }

    public async Task InvokeAsync(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        if (!httpContext.Request.Path.StartsWithSegments(ApiRouteGroups.VersionOnePrefix) || !configuration.GetValue<bool>(ApiOptions.EnabledKey))
        {
            await next(httpContext);
            return;
        }

        var method = httpContext.Request.Method;
        if (HttpMethods.IsOptions(method))
        {
            AnswerPreflight(httpContext.Response);
            return;
        }

        if (!HttpMethods.IsGet(method) && !HttpMethods.IsHead(method))
        {
            httpContext.Response.Headers.Allow = ReadMethods;
            await ApiRefusal.WriteAsync(httpContext, StatusCodes.Status405MethodNotAllowed, "Everything here is read with GET.");
            return;
        }

        ApiUsageTicket ticket;
        try
        {
            var header = httpContext.Request.Headers.Authorization.ToString();
            long? key = null;
            if (header.Length > 0)
            {
                key = header.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase)
                    ? await directory.FindAsync(header[Scheme.Length..].Trim(), httpContext.RequestAborted)
                    : null;
                if (key is null)
                {
                    await ApiRefusal.WriteAsync(httpContext, StatusCodes.Status401Unauthorized, KeyProblem(header));
                    return;
                }
            }

            ticket = await counters.TakeAsync(key, httpContext.RequestAborted);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogUnavailable(logger, exception);
            await ApiRefusal.WriteAsync(httpContext, StatusCodes.Status503ServiceUnavailable, "Keys cannot be checked right now. Try again in a few minutes.");
            return;
        }

        httpContext.Items[TicketItem] = ticket;
        if (ticket.Key is not null)
        {
            var secondsLeft = (long)Math.Ceiling((TimeSpan.FromDays(1) - timeProvider.GetUtcNow().TimeOfDay).TotalSeconds);
            httpContext.Response.OnStarting(() =>
            {
                // Written last, so that an answer from the cache never carries the numbers of somebody else.
                var headers = httpContext.Response.Headers;
                headers["RateLimit-Limit"] = options.Value.RequestsPerDay.ToString(CultureInfo.InvariantCulture);
                headers["RateLimit-Remaining"] = Math.Max(0, ticket.Left).ToString(CultureInfo.InvariantCulture);
                headers["RateLimit-Reset"] = secondsLeft.ToString(CultureInfo.InvariantCulture);
                headers[HeaderNames.AccessControlExposeHeaders] = "RateLimit-Limit, RateLimit-Remaining, RateLimit-Reset, Retry-After";
                return Task.CompletedTask;
            });
            if (ticket.Left < 0)
            {
                await ApiRefusal.WriteAsync(httpContext, StatusCodes.Status429TooManyRequests, "Your key has used all its requests for today. A new day starts at 00:00 UTC.", secondsLeft);
                counters.WriteWhenDue();
                return;
            }
        }

        await next(httpContext);
        counters.WriteWhenDue();
    }

    /// <summary>A browser asks this first when a page of another site wants to send a key.</summary>
    private static void AnswerPreflight(HttpResponse response)
    {
        response.StatusCode = StatusCodes.Status204NoContent;
        response.Headers[HeaderNames.AccessControlAllowOrigin] = "*";
        response.Headers[HeaderNames.AccessControlAllowMethods] = ReadMethods;
        response.Headers[HeaderNames.AccessControlAllowHeaders] = HeaderNames.Authorization;
        response.Headers[HeaderNames.AccessControlMaxAge] = PreflightSeconds;
    }

    /// <summary>What is wrong with a key that was not found, in the words its owner needs to put it right.</summary>
    private string KeyProblem(string header)
    {
        if (header.Contains(Placeholder, StringComparison.OrdinalIgnoreCase))
        {
            return $"{Placeholder} is only a placeholder. Put your own key there. It is free: {answers.PageAddress(KeyPage)}";
        }

        return header.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase)
            ? $"This key does not exist, or it was replaced or deleted. See your key: {answers.PageAddress(KeyPage)}"
            : $"The word Bearer and a space must stand before the key: Authorization: Bearer {Placeholder}";
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The key of a request could not be checked.")]
    private static partial void LogUnavailable(ILogger logger, Exception exception);
}
