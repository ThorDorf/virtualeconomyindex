using Microsoft.AspNetCore.Routing;

namespace VirtualEconomyIndex.Data.Composition;

/// <summary>
/// Maps the endpoints of one feature. The host finds every implementation by assembly scanning
/// (<see cref="ModuleDiscovery"/>) and calls <see cref="MapEndpoints"/> in catalogue order.
/// Implementations need a public parameterless constructor.
/// </summary>
public interface IEndpointModule
{
    void MapEndpoints(IEndpointRouteBuilder endpoints);
}
