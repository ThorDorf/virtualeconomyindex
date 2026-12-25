using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Api.Endpoints.Description;

/// <summary>
/// The description of every address in the OpenAPI format, for Postman, code generators and lists of data interfaces. It is written
/// by hand in <c>openapi.json</c>: change it together with an address or an answer. <c>apis.json</c> tells the same lists where to
/// find it (format APIs.json, apisjson.org): the well-known address is where they look first, the other one where older ones look.
/// </summary>
public sealed class DescriptionEndpointModule : IEndpointModule
{
    private const string FileName = "openapi.json";
    private const string IndexFileName = "apis.json";
    private static readonly string[] ReadMethods = [HttpMethods.Get, HttpMethods.Head];

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        if (endpoints.TryMapVersionOneGroup(out var group))
        {
            group.MapGet("/" + FileName, () => Read(FileName));
            endpoints.MapMethods("/" + IndexFileName, ReadMethods, () => Read(IndexFileName));
            endpoints.MapMethods("/.well-known/" + IndexFileName, ReadMethods, () => Read(IndexFileName));
        }
    }

    private static IResult Read(string fileName) =>
        Results.Stream(typeof(DescriptionEndpointModule).Assembly.GetManifestResourceStream(fileName)!, "application/json; charset=utf-8");
}
