using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Resources;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Hosting;

namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>
/// <c>IStringLocalizer&lt;Shared&gt;</c> over <c>Resources/Shared.resx</c>.
/// </summary>
/// <remarks>
/// The default localizer looks for the embedded resource <c>VirtualEconomyIndex.Web.Resources.Shared</c>. Because
/// <c>Resources/Shared.cs</c> sits beside <c>Resources/Shared.resx</c>, the SDK's <c>DependentUpon</c> convention names
/// the resource after the type instead, <c>VirtualEconomyIndex.Web.Shared</c>, and every lookup would return its key.
/// This localizer reads whichever of the two names the assembly holds, so it keeps working if the project file later
/// switches the convention off.
/// </remarks>
public sealed class SharedStringLocalizer : IStringLocalizer<Shared>
{
    private readonly ResourceManagerStringLocalizer inner;

    public SharedStringLocalizer(ILoggerFactory loggerFactory)
    {
        ArgumentNullException.ThrowIfNull(loggerFactory);

        var assembly = typeof(Shared).Assembly;
        var baseName = ResolveBaseName(assembly);
        inner = new ResourceManagerStringLocalizer(
            new ResourceManager(baseName, assembly),
            assembly,
            baseName,
            new ResourceNamesCache(),
            loggerFactory.CreateLogger<SharedStringLocalizer>());
    }

    public LocalizedString this[string name] => inner[name];

    public LocalizedString this[string name, params object[] arguments] => inner[name, arguments];

    [SuppressMessage("Globalization", "CA1304:Specify CultureInfo", Justification = "IStringLocalizer reads the current user interface culture by design; the overload with a culture is protected.")]
    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => inner.GetAllStrings(includeParentCultures);

    /// <summary>The embedded resource name of <c>Resources/Shared.resx</c> in <paramref name="assembly"/>, without <c>.resources</c>.</summary>
    public static string ResolveBaseName(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        string[] candidates =
        [
            $"{typeof(Shared).Namespace}.{WebHostServiceCollectionExtensions.ResourcesPath}.{nameof(Shared)}",
            typeof(Shared).FullName!,
        ];
        var resourceNames = assembly.GetManifestResourceNames();
        foreach (var candidate in candidates)
        {
            if (resourceNames.Contains(candidate + ".resources", StringComparer.Ordinal))
            {
                return candidate;
            }
        }

        throw new InvalidOperationException(
            $"The assembly {assembly.GetName().Name} holds none of the resources {string.Join(", ", candidates)}.");
    }
}
