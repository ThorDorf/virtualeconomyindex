namespace VirtualEconomyIndex.Web.Seo.Normalisation;

/// <summary>Answers one 301 to the canonical form of a GET or HEAD URL (rule 2 of architecture section 3.1).</summary>
public sealed class CanonicalPathMiddleware
{
    public const string CacheControlValue = "public, max-age=3600";

    private readonly RequestDelegate next;
    private readonly ICanonicalPathResolver resolver;

    public CanonicalPathMiddleware(RequestDelegate next, ICanonicalPathResolver resolver)
    {
        this.next = next;
        this.resolver = resolver;
    }

    public Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var request = context.Request;
        if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
        {
            return next(context);
        }

        var canonical = resolver.Resolve(request.Path.Value ?? "/", request.QueryString.Value ?? string.Empty);
        if (!canonical.Changed)
        {
            return next(context);
        }

        context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
        context.Response.Headers.Location = new PathString(canonical.Path).ToUriComponent() + canonical.QueryString;
        context.Response.Headers.CacheControl = CacheControlValue;
        return Task.CompletedTask;
    }
}
