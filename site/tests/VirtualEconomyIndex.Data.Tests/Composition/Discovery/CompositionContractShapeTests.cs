using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Tests.Composition.Discovery;

/// <summary>Pins the composition contracts to architecture section 2.3.</summary>
public sealed class CompositionContractShapeTests
{
    [Fact]
    public void IFeatureModule_has_only_Register()
    {
        var method = Assert.Single(typeof(IFeatureModule).GetMethods());
        Assert.Equal(nameof(IFeatureModule.Register), method.Name);
        Assert.Equal(typeof(void), method.ReturnType);
        Assert.Equal(
            [typeof(IServiceCollection), typeof(IConfiguration), typeof(IHostEnvironment)],
            method.GetParameters().Select(parameter => parameter.ParameterType));
        Assert.Equal(["services", "configuration", "environment"], method.GetParameters().Select(parameter => parameter.Name));
    }

    [Fact]
    public void IEndpointModule_has_only_MapEndpoints()
    {
        var method = Assert.Single(typeof(IEndpointModule).GetMethods());
        Assert.Equal(nameof(IEndpointModule.MapEndpoints), method.Name);
        Assert.Equal(typeof(void), method.ReturnType);
        Assert.Equal([typeof(IEndpointRouteBuilder)], method.GetParameters().Select(parameter => parameter.ParameterType));
    }

    [Fact]
    public void ModuleDiscovery_exposes_the_two_extension_methods()
    {
        var methods = typeof(ModuleDiscovery).GetMethods(BindingFlags.Public | BindingFlags.Static);

        Assert.Equal(
            [nameof(ModuleDiscovery.AddVirtualEconomyIndexModules), nameof(ModuleDiscovery.MapVirtualEconomyIndexEndpoints)],
            methods.Select(method => method.Name).Order(StringComparer.Ordinal));
        var add = methods.Single(method => method.Name == nameof(ModuleDiscovery.AddVirtualEconomyIndexModules));
        Assert.Equal(typeof(IHostApplicationBuilder), add.ReturnType);
        Assert.Equal([typeof(IHostApplicationBuilder)], add.GetParameters().Select(parameter => parameter.ParameterType));
        var map = methods.Single(method => method.Name == nameof(ModuleDiscovery.MapVirtualEconomyIndexEndpoints));
        Assert.Equal(typeof(IEndpointRouteBuilder), map.ReturnType);
        Assert.Equal([typeof(IEndpointRouteBuilder)], map.GetParameters().Select(parameter => parameter.ParameterType));
    }
}
