using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;

namespace VirtualEconomyIndex.Web.Tests.Hosting;

/// <summary>Sends a request to <see cref="HostingProbeEndpointModule"/> from a chosen remote address.</summary>
public static class HostingProbe
{
    public static async Task<string[]> SendAsync(TestServer server, IPAddress remoteAddress, IReadOnlyDictionary<string, string> headers)
    {
        var context = await server.SendAsync(httpContext =>
        {
            httpContext.Request.Method = HttpMethods.Get;
            httpContext.Request.Path = HostingProbeEndpointModule.Path;
            httpContext.Connection.RemoteIpAddress = remoteAddress;
            foreach (var header in headers)
            {
                httpContext.Request.Headers[header.Key] = header.Value;
            }
        });

        Assert.Equal(StatusCodes.Status200OK, context.Response.StatusCode);
        using var reader = new StreamReader(context.Response.Body);
        var body = await reader.ReadToEndAsync();
        return body.Split('|');
    }
}
