using Microsoft.AspNetCore.Http.Features;
using VirtualEconomyIndex.Web.Features.PageCompression;

namespace VirtualEconomyIndex.Web.Features.WarmUp;

/// <summary>
/// The request pipeline of the site, kept when the application starts, so that a page can be made without a network request.
/// Under IIS the process does not know an address of its own to call.
/// </summary>
public sealed class RequestPipeline(IHttpContextFactory contextFactory)
{
    private static readonly object WarmUpItemKey = new();

    private RequestDelegate? pipeline;

    /// <summary>True for a request made here and not by a visitor; it is not counted as a page view.</summary>
    public static bool IsWarmUp(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return context.Items.ContainsKey(WarmUpItemKey);
    }

    /// <summary>Asks for one page as a visitor of <paramref name="origin"/> would; the answer goes to the output cache only.</summary>
    /// <returns>The status code, or null before the application has started.</returns>
    public async Task<int?> GetAsync(Uri origin, string path, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(origin);
        if (pipeline is null)
        {
            return null;
        }

        var features = new FeatureCollection();
        features.Set<IHttpRequestFeature>(new HttpRequestFeature
        {
            Method = HttpMethods.Get,
            Protocol = HttpProtocol.Http11,
            Scheme = origin.Scheme,
            Path = path,
            RawTarget = path,
            Headers = { Host = origin.Authority, AcceptEncoding = PageEncoding.Brotli },
        });
        features.Set<IHttpResponseFeature>(new HttpResponseFeature());
        features.Set<IHttpResponseBodyFeature>(new StreamResponseBodyFeature(Stream.Null));
        features.Set<IHttpRequestLifetimeFeature>(new HttpRequestLifetimeFeature { RequestAborted = cancellationToken });

        var context = contextFactory.Create(features);
        try
        {
            context.Items[WarmUpItemKey] = true;
            await pipeline(context);
            return context.Response.StatusCode;
        }
        finally
        {
            contextFactory.Dispose(context);
        }
    }

    internal RequestDelegate Keep(RequestDelegate next) => pipeline = next;
}
