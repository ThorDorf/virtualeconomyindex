namespace VirtualEconomyIndex.Web.Features.SecurityHeaders;

/// <summary>
/// Adds <see cref="SecurityHeadersMiddleware"/> at the start of the pipeline, after the host's forwarded headers and
/// error handling (registered before this filter), so <c>Request.IsHttps</c> is already known.
/// </summary>
public sealed class SecurityHeadersStartupFilter : IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
    {
        ArgumentNullException.ThrowIfNull(next);

        return application =>
        {
            application.UseMiddleware<SecurityHeadersMiddleware>();
            next(application);
        };
    }
}
