using System.Collections.ObjectModel;
using System.Reflection;
using Microsoft.Extensions.DependencyModel;

namespace VirtualEconomyIndex.Data.Composition;

/// <summary>
/// The feature modules, endpoint modules and configuration fragments found by assembly scanning
/// (architecture section 2.3). Created once by <see cref="ModuleDiscovery.AddVirtualEconomyIndexModules(Microsoft.Extensions.Hosting.IHostApplicationBuilder)"/>
/// and registered as a singleton.
/// </summary>
public sealed class ModuleCatalogue
{
    private const string AssemblyNamePrefix = "VirtualEconomyIndex.";
    private const string ConfigurationDirectoryName = "Configuration";
    private const string ConfigurationFragmentSearchPattern = "*.json";

    private ModuleCatalogue(
        IReadOnlyList<Type> moduleTypes,
        IReadOnlyList<IFeatureModule> featureModules,
        IReadOnlyList<IEndpointModule> endpointModules,
        string configurationDirectoryPath,
        IReadOnlyList<string> configurationFragmentFileNames)
    {
        ModuleTypes = moduleTypes;
        FeatureModules = featureModules;
        EndpointModules = endpointModules;
        ConfigurationDirectoryPath = configurationDirectoryPath;
        ConfigurationFragmentFileNames = configurationFragmentFileNames;
    }

    /// <summary>Every module class found, in ordinal order of full type name, each once.</summary>
    public IReadOnlyList<Type> ModuleTypes { get; }

    /// <summary>One instance per class implementing <see cref="IFeatureModule"/>, in ordinal order of full type name.</summary>
    public IReadOnlyList<IFeatureModule> FeatureModules { get; }

    /// <summary>One instance per class implementing <see cref="IEndpointModule"/>, in ordinal order of full type name.
    /// A class implementing both interfaces is the same instance in both lists.</summary>
    public IReadOnlyList<IEndpointModule> EndpointModules { get; }

    /// <summary>The folder the configuration fragments are read from: <c>AppContext.BaseDirectory/Configuration</c>.</summary>
    public string ConfigurationDirectoryPath { get; }

    /// <summary>File names of the configuration fragments (<c>Configuration/*.json</c>), in ordinal order.</summary>
    public IReadOnlyList<string> ConfigurationFragmentFileNames { get; }

    /// <summary>
    /// Scans every runtime library of <see cref="DependencyContext.Default"/> whose name starts with
    /// <c>VirtualEconomyIndex.</c>, plus the entry assembly.
    /// </summary>
    public static ModuleCatalogue Load()
    {
        var assemblies = new List<Assembly>();
        var dependencyContext = DependencyContext.Default;
        if (dependencyContext is not null)
        {
            foreach (var library in dependencyContext.RuntimeLibraries)
            {
                if (library.Name.StartsWith(AssemblyNamePrefix, StringComparison.Ordinal))
                {
                    assemblies.Add(Assembly.Load(new AssemblyName(library.Name)));
                }
            }
        }

        var entryAssembly = Assembly.GetEntryAssembly();
        if (entryAssembly is not null)
        {
            assemblies.Add(entryAssembly);
        }

        return Load(assemblies);
    }

    /// <summary>Scans the given assemblies only. Used by tests.</summary>
    public static ModuleCatalogue Load(IEnumerable<Assembly> assemblies)
    {
        return Load(assemblies, Path.Combine(AppContext.BaseDirectory, ConfigurationDirectoryName));
    }

    internal static ModuleCatalogue Load(IEnumerable<Assembly> assemblies, string configurationDirectoryPath)
    {
        ArgumentNullException.ThrowIfNull(assemblies);
        ArgumentNullException.ThrowIfNull(configurationDirectoryPath);

        var moduleTypes = assemblies
            .Distinct()
            .SelectMany(assembly => assembly.GetTypes())
            .Where(IsModuleType)
            .Distinct()
            .OrderBy(type => type.FullName, StringComparer.Ordinal)
            .ToList();

        var featureModules = new List<IFeatureModule>();
        var endpointModules = new List<IEndpointModule>();
        foreach (var moduleType in moduleTypes)
        {
            var instance = Activator.CreateInstance(moduleType)!;
            if (instance is IFeatureModule featureModule)
            {
                featureModules.Add(featureModule);
            }

            if (instance is IEndpointModule endpointModule)
            {
                endpointModules.Add(endpointModule);
            }
        }

        return new ModuleCatalogue(
            new ReadOnlyCollection<Type>(moduleTypes),
            new ReadOnlyCollection<IFeatureModule>(featureModules),
            new ReadOnlyCollection<IEndpointModule>(endpointModules),
            configurationDirectoryPath,
            new ReadOnlyCollection<string>(FindConfigurationFragmentFileNames(configurationDirectoryPath)));
    }

    /// <summary>One line for the start-up log: module count, module type names and fragment names.</summary>
    public string Describe()
    {
        var moduleNames = ModuleTypes.Count == 0 ? "none" : string.Join(", ", ModuleTypes.Select(type => type.FullName));
        var fragmentNames = ConfigurationFragmentFileNames.Count == 0 ? "none" : string.Join(", ", ConfigurationFragmentFileNames);
        return $"{ModuleTypes.Count} modules: {moduleNames}; {ConfigurationFragmentFileNames.Count} configuration fragments: {fragmentNames}";
    }

    private static bool IsModuleType(Type type)
    {
        return type.IsClass
            && !type.IsAbstract
            && !type.ContainsGenericParameters
            && (typeof(IFeatureModule).IsAssignableFrom(type) || typeof(IEndpointModule).IsAssignableFrom(type))
            && type.GetConstructor(Type.EmptyTypes) is not null;
    }

    private static List<string> FindConfigurationFragmentFileNames(string configurationDirectoryPath)
    {
        if (!Directory.Exists(configurationDirectoryPath))
        {
            return [];
        }

        return Directory
            .EnumerateFiles(configurationDirectoryPath, ConfigurationFragmentSearchPattern, SearchOption.TopDirectoryOnly)
            .Select(path => Path.GetFileName(path))
            .Where(fileName => fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            .OrderBy(fileName => fileName, StringComparer.Ordinal)
            .ToList();
    }
}
