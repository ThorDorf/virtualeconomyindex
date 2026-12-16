using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Data.Tests.Composition.Discovery;

public sealed class ModuleCatalogueTests
{
    private static ModuleCatalogue LoadTestAssembly()
    {
        return ModuleCatalogue.Load([typeof(ModuleCatalogueTests).Assembly]);
    }

    [Fact]
    public void Modules_are_in_ordinal_order_of_full_type_name()
    {
        var catalogue = LoadTestAssembly();

        var names = catalogue.ModuleTypes.Select(type => type.FullName!).ToList();
        Assert.Equal(names.Order(StringComparer.Ordinal), names);
        Assert.Equal(
            [typeof(DiscoveryFixtureAlphaModule), typeof(DiscoveryFixtureBetaModule), typeof(DiscoveryFixtureFeatureAndEndpointModule)],
            catalogue.FeatureModules.Select(module => module.GetType()).Where(IsFixture));
    }

    [Fact]
    public void Abstract_and_constructorless_modules_are_skipped()
    {
        var catalogue = LoadTestAssembly();

        Assert.DoesNotContain(typeof(DiscoveryFixtureAbstractModule), catalogue.ModuleTypes);
        Assert.DoesNotContain(typeof(DiscoveryFixtureWithoutParameterlessConstructorModule), catalogue.ModuleTypes);
    }

    [Fact]
    public void A_class_implementing_both_interfaces_is_created_once()
    {
        var catalogue = LoadTestAssembly();

        var featureModule = Assert.Single(catalogue.FeatureModules.OfType<DiscoveryFixtureFeatureAndEndpointModule>());
        var endpointModule = Assert.Single(catalogue.EndpointModules.OfType<DiscoveryFixtureFeatureAndEndpointModule>());
        Assert.Same(featureModule, endpointModule);
        Assert.Single(catalogue.ModuleTypes, type => type == typeof(DiscoveryFixtureFeatureAndEndpointModule));
    }

    [Fact]
    public void The_same_assembly_given_twice_is_scanned_once()
    {
        var assembly = typeof(ModuleCatalogueTests).Assembly;

        var catalogue = ModuleCatalogue.Load([assembly, assembly]);

        Assert.Single(catalogue.ModuleTypes, type => type == typeof(DiscoveryFixtureAlphaModule));
    }

    [Fact]
    public void Default_load_finds_modules_of_the_VirtualEconomyIndex_libraries()
    {
        var catalogue = ModuleCatalogue.Load();

        Assert.Contains(typeof(DiscoveryFixtureAlphaModule), catalogue.ModuleTypes);
        Assert.Contains(typeof(DiscoveryFixtureFeatureAndEndpointModule), catalogue.ModuleTypes);
    }

    [Fact]
    public void Configuration_fragments_are_the_json_files_of_the_output_folder_in_ordinal_order()
    {
        var catalogue = LoadTestAssembly();

        Assert.Equal(Path.Combine(AppContext.BaseDirectory, "Configuration"), catalogue.ConfigurationDirectoryPath);
        Assert.Contains("Data.DiscoveryProbe.json", catalogue.ConfigurationFragmentFileNames);
        Assert.Equal(catalogue.ConfigurationFragmentFileNames.Order(StringComparer.Ordinal), catalogue.ConfigurationFragmentFileNames);
    }

    [Fact]
    public void Fragments_are_sorted_ordinally_and_other_files_are_ignored()
    {
        var directoryPath = Directory.CreateTempSubdirectory("module-catalogue-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(directoryPath, "Web.alpha.json"), "{}");
            File.WriteAllText(Path.Combine(directoryPath, "Web.Zeta.json"), "{}");
            File.WriteAllText(Path.Combine(directoryPath, "Data.a.json"), "{}");
            File.WriteAllText(Path.Combine(directoryPath, "notes.txt"), string.Empty);

            var catalogue = ModuleCatalogue.Load([typeof(ModuleCatalogueTests).Assembly], directoryPath);

            Assert.Equal(["Data.a.json", "Web.Zeta.json", "Web.alpha.json"], catalogue.ConfigurationFragmentFileNames);
        }
        finally
        {
            Directory.Delete(directoryPath, recursive: true);
        }
    }

    [Fact]
    public void A_missing_configuration_folder_gives_no_fragments()
    {
        var directoryPath = Path.Combine(Path.GetTempPath(), "module-catalogue-missing-" + Guid.NewGuid().ToString("N"));

        var catalogue = ModuleCatalogue.Load([typeof(ModuleCatalogueTests).Assembly], directoryPath);

        Assert.Empty(catalogue.ConfigurationFragmentFileNames);
    }

    [Fact]
    public void Describe_is_one_line_with_count_type_names_and_fragment_names()
    {
        var catalogue = LoadTestAssembly();

        var description = catalogue.Describe();

        Assert.DoesNotContain('\n', description);
        Assert.StartsWith($"{catalogue.ModuleTypes.Count} modules: ", description, StringComparison.Ordinal);
        Assert.Contains(typeof(DiscoveryFixtureAlphaModule).FullName!, description, StringComparison.Ordinal);
        Assert.Contains("Data.DiscoveryProbe.json", description, StringComparison.Ordinal);
    }

    private static bool IsFixture(Type type)
    {
        return type.Name.StartsWith("DiscoveryFixture", StringComparison.Ordinal);
    }
}
