using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Api.Endpoints.Description;

/// <summary>
/// The description of every address in the OpenAPI format, for Postman, code generators and lists of data interfaces. It is written
/// by hand in <c>openapi.json</c>: change it together with an address or an answer.
/// </summary>
public sealed class DescriptionEndpointModule : IEndpointModule
{
    private const string FileName = "openapi.json";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        if (endpoints.TryMapVersionOneGroup(out var group))
        {
            group.MapGet("/" + FileName, () => Results.Stream(typeof(DescriptionEndpointModule).Assembly.GetManifestResourceStream(FileName)!, "application/json; charset=utf-8"));
        }
    }
}
