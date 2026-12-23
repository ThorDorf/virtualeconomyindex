using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using VirtualEconomyIndex.Api.Composition;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Api.Endpoints;

/// <summary>Answers every other address under <c>/api/v1</c> with an error a program can read, not with the site's error page.</summary>
public sealed class UnknownAddressEndpointModule : IEndpointModule
{
    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        if (endpoints.TryMapVersionOneGroup(out var group))
        {
            group.MapGet("/{**address}", () => ApiAnswers.NotFound("There is nothing at this address. /api/docs/ lists the addresses."));
        }
    }
}
