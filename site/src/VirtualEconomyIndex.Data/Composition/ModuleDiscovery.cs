using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;

namespace VirtualEconomyIndex.Data.Composition;

/// <summary>
/// Self-registration (decision REPO-3, architecture section 2.3): the host calls these two methods and nothing else
/// to register features, their configuration fragments and their endpoints.
/// </summary>
public static class ModuleDiscovery
{
    /// <summary>
    /// Loads the <see cref="ModuleCatalogue"/>, registers it as a singleton, adds every
    /// <c>Configuration/*.json</c> fragment at the front of the configuration sources (so <c>appsettings*.json</c>,
    /// environment variables and the command line still win) and calls <see cref="IFeatureModule.Register"/>
    /// on every feature module. Calling it twice throws <see cref="InvalidOperationException"/>.
    /// </summary>
    public static IHostApplicationBuilder AddVirtualEconomyIndexModules(this IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ThrowIfAlreadyAdded(builder);
        return builder.AddVirtualEconomyIndexModules(ModuleCatalogue.Load());
    }

    /// <summary>
    /// Calls <see cref="IEndpointModule.MapEndpoints"/> on every endpoint module, in catalogue order.
    /// </summary>
    public static IEndpointRouteBuilder MapVirtualEconomyIndexEndpoints(this IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        var catalogue = endpoints.ServiceProvider.GetService<ModuleCatalogue>()
            ?? throw new InvalidOperationException(
                $"{nameof(MapVirtualEconomyIndexEndpoints)} needs the module catalogue: call {nameof(AddVirtualEconomyIndexModules)} on the host builder first.");

        foreach (var endpointModule in catalogue.EndpointModules)
        {
            endpointModule.MapEndpoints(endpoints);
        }

        return endpoints;
    }

    internal static IHostApplicationBuilder AddVirtualEconomyIndexModules(this IHostApplicationBuilder builder, ModuleCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(catalogue);
        ThrowIfAlreadyAdded(builder);

        builder.Services.AddSingleton(catalogue);
        InsertConfigurationFragments(builder, catalogue);

        foreach (var featureModule in catalogue.FeatureModules)
        {
            featureModule.Register(builder.Services, builder.Configuration, builder.Environment);
        }

        return builder;
    }

    private static void ThrowIfAlreadyAdded(IHostApplicationBuilder builder)
    {
        if (builder.Services.Any(descriptor => descriptor.ServiceType == typeof(ModuleCatalogue)))
        {
            throw new InvalidOperationException(
                $"{nameof(AddVirtualEconomyIndexModules)} has already been called on this host builder; call it once.");
        }
    }

    private static void InsertConfigurationFragments(IHostApplicationBuilder builder, ModuleCatalogue catalogue)
    {
        if (catalogue.ConfigurationFragmentFileNames.Count == 0)
        {
            return;
        }

        var fileProvider = new PhysicalFileProvider(catalogue.ConfigurationDirectoryPath);
        var position = 0;
        foreach (var fileName in catalogue.ConfigurationFragmentFileNames)
        {
            var source = new JsonConfigurationSource
            {
                FileProvider = fileProvider,
                Path = fileName,
                Optional = false,
                ReloadOnChange = false,
            };
            builder.Configuration.Sources.Insert(position, source);
            position++;
        }
    }
}
