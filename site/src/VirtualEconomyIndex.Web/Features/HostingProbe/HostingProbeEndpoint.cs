using Microsoft.Net.Http.Headers;

namespace VirtualEconomyIndex.Web.Features.HostingProbe;

/// <summary>
/// <c>GET /owner/hosting-probe?key=&lt;Owner:Key&gt;</c> (task OPS-021): plain text, one line per fact about the hosting.
/// A wrong or missing key, or no configured key, gives 404. Never cached (<c>Cache-Control: no-store</c>, no output
/// cache) and <c>X-Robots-Tag: noindex</c>.
/// </summary>
public static class HostingProbeEndpoint
{
    public const string Path = "/owner/hosting-probe";

    public const string ContentType = "text/plain; charset=utf-8";

    public static IEndpointRouteBuilder MapHostingProbe(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints
            .MapGet(Path, HandleAsync)
            .AllowAnonymous()
            .CacheOutput(policy => policy.NoCache())
            .WithDisplayName("Hosting probe");
        return endpoints;
    }

    private static async Task<IResult> HandleAsync(HttpContext context, IConfiguration configuration, HostingProbeReport report)
    {
        context.Response.Headers[HeaderNames.CacheControl] = "no-store";
        context.Response.Headers["X-Robots-Tag"] = "noindex";

        var suppliedKey = context.Request.Query[OwnerKeyCheck.QueryParameterName].ToString();
        if (!OwnerKeyCheck.IsAccepted(suppliedKey, configuration[OwnerKeyCheck.ConfigurationKey]))
        {
            return Results.NotFound();
        }

        var lines = await report.CreateAsync(context, context.RequestAborted).ConfigureAwait(false);
        return Results.Text(string.Join('\n', lines) + "\n", ContentType);
    }
}
