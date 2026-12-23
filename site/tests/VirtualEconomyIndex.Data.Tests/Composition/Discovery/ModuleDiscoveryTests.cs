using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Tests.Composition.Discovery;

// The environment variable test changes process state; every test that reads DiscoveryProbe:Value stays in this class,
// which xUnit runs one test at a time.
public sealed class ModuleDiscoveryTests
{
    private const string ProbeKey = "DiscoveryProbe:Value";
    private const string ProbeEnvironmentVariable = "DiscoveryProbe__Value";

    [Fact]
    public void The_probe_fragment_is_copied_to_the_output_folder()
    {
        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "Configuration", "Data.DiscoveryProbe.json")));
    }

    [Fact]
    public void The_fragment_is_loaded()
    {
        var builder = CreateBuilder();

        builder.AddVirtualEconomyIndexModules();

        Assert.Equal("fragment", builder.Configuration[ProbeKey]);
    }

    [Fact]
    public void An_environment_variable_overrides_the_fragment()
    {
        Environment.SetEnvironmentVariable(ProbeEnvironmentVariable, "environment");
        try
        {
            var builder = CreateBuilder();

            builder.AddVirtualEconomyIndexModules();

            Assert.Equal("environment", builder.Configuration[ProbeKey]);
        }
        finally
        {
            Environment.SetEnvironmentVariable(ProbeEnvironmentVariable, null);
        }
    }

    [Fact]
    public void A_source_added_before_discovery_still_wins_over_the_fragment()
    {
        var builder = CreateBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { [ProbeKey] = "appsettings" });

        builder.AddVirtualEconomyIndexModules();

        Assert.Equal("appsettings", builder.Configuration[ProbeKey]);
    }

    [Fact]
    public void All_fragments_together_are_one_source_at_the_front()
    {
        var builder = CreateBuilder();
        var sourcesBefore = builder.Configuration.Sources.ToList();

        builder.AddVirtualEconomyIndexModules();

        Assert.NotEmpty(GetCatalogue(builder).ConfigurationFragmentFileNames);
        Assert.Equal(sourcesBefore, builder.Configuration.Sources.Skip(1));
        var values = Assert.IsType<MemoryConfigurationSource>(builder.Configuration.Sources[0]).InitialData!;
        Assert.Contains(values, pair => pair.Key == ProbeKey);
    }

    [Fact]
    public void A_later_fragment_wins_and_a_missing_or_broken_fragment_fails()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(directory.FullName, "A.json"), """{ "Section": { "Value": "first", "Only": "A", "Empty": null, "List": [ "one", "two" ] } }""");
            File.WriteAllText(Path.Combine(directory.FullName, "B.json"), """{ "section": { "value": "second" } }""");
            File.WriteAllText(Path.Combine(directory.FullName, "Broken.json"), "{");

            var values = ConfigurationFragments.Read(directory.FullName, ["A.json", "B.json"]);

            Assert.Equal("second", values["Section:Value"]);
            Assert.Equal("A", values["Section:Only"]);
            Assert.Equal("two", values["Section:List:1"]);
            Assert.True(values.ContainsKey("Section:Empty"));
            Assert.False(values.ContainsKey("Section"));
            Assert.Throws<FileNotFoundException>(() => ConfigurationFragments.Read(directory.FullName, ["C.json"]));
            Assert.Throws<InvalidDataException>(() => ConfigurationFragments.Read(directory.FullName, ["Broken.json"]));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Feature_modules_are_registered_and_the_catalogue_is_a_singleton()
    {
        var builder = CreateBuilder();

        builder.AddVirtualEconomyIndexModules();

        using var host = builder.Build();
        var registeredModuleTypes = host.Services.GetServices<DiscoveryFixtureRegistration>().Select(registration => registration.ModuleType).ToList();
        Assert.Contains(typeof(DiscoveryFixtureAlphaModule), registeredModuleTypes);
        Assert.Contains(typeof(DiscoveryFixtureBetaModule), registeredModuleTypes);
        Assert.Contains(typeof(DiscoveryFixtureFeatureAndEndpointModule), registeredModuleTypes);
        Assert.DoesNotContain(typeof(DiscoveryFixtureWithoutParameterlessConstructorModule), registeredModuleTypes);
        Assert.Same(host.Services.GetRequiredService<ModuleCatalogue>(), host.Services.GetRequiredService<ModuleCatalogue>());
    }

    [Fact]
    public void A_second_call_throws()
    {
        var builder = CreateBuilder();
        builder.AddVirtualEconomyIndexModules();

        Assert.Throws<InvalidOperationException>(() => builder.AddVirtualEconomyIndexModules());
    }

    [Fact]
    public void Endpoint_modules_are_mapped()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.AddVirtualEconomyIndexModules();
        var application = builder.Build();

        application.MapVirtualEconomyIndexEndpoints();

        var routePatterns = ((IEndpointRouteBuilder)application).DataSources
            .SelectMany(dataSource => dataSource.Endpoints)
            .OfType<RouteEndpoint>()
            .Select(endpoint => endpoint.RoutePattern.RawText)
            .ToList();
        Assert.Contains(DiscoveryFixtureFeatureAndEndpointModule.RoutePattern, routePatterns);
    }

    [Fact]
    public void Mapping_without_the_catalogue_throws()
    {
        var application = WebApplication.CreateSlimBuilder().Build();

        var exception = Assert.Throws<InvalidOperationException>(() => application.MapVirtualEconomyIndexEndpoints());

        Assert.Contains(nameof(ModuleDiscovery.AddVirtualEconomyIndexModules), exception.Message, StringComparison.Ordinal);
    }

    private static HostApplicationBuilder CreateBuilder()
    {
        return Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = [] });
    }

    private static ModuleCatalogue GetCatalogue(HostApplicationBuilder builder)
    {
        return (ModuleCatalogue)builder.Services.Single(descriptor => descriptor.ServiceType == typeof(ModuleCatalogue)).ImplementationInstance!;
    }
}
