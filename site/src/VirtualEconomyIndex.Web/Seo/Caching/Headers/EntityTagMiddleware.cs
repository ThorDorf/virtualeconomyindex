using System.Security.Cryptography;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Seo.Caching.Headers;

/// <summary>
/// Gives every <c>GET</c> or <c>HEAD</c> response with status 200, content type <c>text/html</c> and a body of at most
/// <see cref="OutputCachePoliciesServiceCollectionExtensions.MaximumBodySizeBytes"/> a strong <c>ETag</c> (the first 32
/// hexadecimal characters of the SHA-256 of the body) and answers conditional requests with 304 and no body
/// (playbook sections 4.2 and 4.9, architecture section 3.3). Larger and other responses stream through untouched.
/// Every response with status 500 or above gets <c>Cache-Control: no-store</c>.
/// </summary>
public sealed class EntityTagMiddleware
{
    public const string NoStore = "no-store";

    private const int EntityTagHexadecimalLength = 32;

    private readonly RequestDelegate next;
    private readonly long maximumBodySizeBytes;

    public EntityTagMiddleware(RequestDelegate next)
    {
        ArgumentNullException.ThrowIfNull(next);
        this.next = next;
        maximumBodySizeBytes = OutputCachePoliciesServiceCollectionExtensions.MaximumBodySizeBytes;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var response = context.Response;
        response.OnStarting(
            static state =>
            {
                var startingResponse = (HttpResponse)state;
                if (startingResponse.StatusCode >= StatusCodes.Status500InternalServerError)
                {
                    startingResponse.Headers.CacheControl = NoStore;
                }

                return Task.CompletedTask;
            },
            response);

        var request = context.Request;
        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        var originalBody = response.Body;
        await using var bufferingStream = new EntityTagBufferingStream(originalBody, response, maximumBodySizeBytes);
        response.Body = bufferingStream;
        try
        {
            await next(context).ConfigureAwait(false);

            // Flushes a pipe writer the framework may have created over the buffering stream.
            await response.CompleteAsync().ConfigureAwait(false);
        }
        finally
        {
            response.Body = originalBody;
        }

        if (bufferingStream.IsPassingThrough)
        {
            return;
        }

        var body = bufferingStream.BufferedBody;
        if (EntityTagBufferingStream.IsTaggable(response))
        {
            var entityTag = CreateEntityTag(body.Span);
            response.Headers.ETag = entityTag.ToString();
            if (IsNotModified(request, response, entityTag))
            {
                response.StatusCode = StatusCodes.Status304NotModified;
                response.ContentLength = null;
                return;
            }
        }

        if (body.Length > 0)
        {
            response.ContentLength = body.Length;
            await originalBody.WriteAsync(body, context.RequestAborted).ConfigureAwait(false);
        }
    }

    /// <summary>A strong tag of the first 32 lower-case hexadecimal characters of the SHA-256 of <paramref name="body"/>.</summary>
    public static EntityTagHeaderValue CreateEntityTag(ReadOnlySpan<byte> body)
    {
        var hash = SHA256.HashData(body);
        var hexadecimal = Convert.ToHexStringLower(hash)[..EntityTagHexadecimalLength];
        return new EntityTagHeaderValue("\"" + hexadecimal + "\"");
    }

    private static bool IsNotModified(HttpRequest request, HttpResponse response, EntityTagHeaderValue entityTag)
    {
        var ifNoneMatch = request.Headers.IfNoneMatch;
        if (!string.IsNullOrEmpty(ifNoneMatch))
        {
            if (!EntityTagHeaderValue.TryParseList(ifNoneMatch, out var requestedTags))
            {
                return false;
            }

            // If-None-Match uses the weak comparison (RFC 9110 section 13.1.2).
            return requestedTags.Any(requested =>
                requested.Equals(EntityTagHeaderValue.Any) || requested.Compare(entityTag, useStrongComparison: false));
        }

        var ifModifiedSince = request.Headers.IfModifiedSince;
        var lastModified = response.Headers.LastModified;
        if (string.IsNullOrEmpty(ifModifiedSince) || string.IsNullOrEmpty(lastModified))
        {
            return false;
        }

        return HeaderUtilities.TryParseDate(ifModifiedSince.ToString(), out var requestedTime)
            && HeaderUtilities.TryParseDate(lastModified.ToString(), out var modifiedTime)
            && requestedTime >= modifiedTime;
    }
}
