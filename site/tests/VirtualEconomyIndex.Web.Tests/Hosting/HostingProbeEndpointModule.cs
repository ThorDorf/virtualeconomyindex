using System.Globalization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Tests.Hosting;

/// <summary>
/// A test-only endpoint, found by module discovery like any feature, that reports what the pipeline made of a request:
/// <c>culture|user interface culture|remote address|is HTTPS</c>.
/// </summary>
public sealed class HostingProbeEndpointModule : IEndpointModule
{
    public const string Path = "/testing/hosting-probe/";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(Path, (HttpContext context) => string.Join(
            '|',
            CultureInfo.CurrentCulture.Name,
            CultureInfo.CurrentUICulture.Name,
            context.Connection.RemoteIpAddress?.ToString() ?? "none",
            context.Request.IsHttps ? "https" : "http"));
    }
}
