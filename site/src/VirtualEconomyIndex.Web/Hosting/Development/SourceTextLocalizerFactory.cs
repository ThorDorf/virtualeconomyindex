using System.Collections.Concurrent;
using System.Globalization;
using System.Reflection;
using System.Resources;
using System.Xml.Linq;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;

namespace VirtualEconomyIndex.Web.Hosting.Development;

/// <summary>
/// Development only: reads the texts from the .resx files in the source folder instead of the built assembly, so that a
/// changed text is on the page at the next request, without a build. Texts of other projects come from their assemblies.
/// </summary>
internal sealed class SourceTextLocalizerFactory(
    IOptions<LocalizationOptions> localizationOptions,
    ILoggerFactory loggerFactory,
    IWebHostEnvironment environment) : ResourceManagerStringLocalizerFactory(localizationOptions, loggerFactory)
{
    private readonly ResourceNamesCache resourceNamesCache = new();
    private readonly ILogger logger = loggerFactory.CreateLogger<SourceTextLocalizerFactory>();

    protected override ResourceManagerStringLocalizer CreateResourceManagerStringLocalizer(Assembly assembly, string baseName)
    {
        ArgumentNullException.ThrowIfNull(assembly);
        ArgumentNullException.ThrowIfNull(baseName);

        var assemblyPrefix = assembly.GetName().Name + ".";
        if (assembly != typeof(SourceTextLocalizerFactory).Assembly || !baseName.StartsWith(assemblyPrefix, StringComparison.Ordinal))
        {
            return base.CreateResourceManagerStringLocalizer(assembly, baseName);
        }

        var pathWithoutExtension = Path.Combine(environment.ContentRootPath, baseName[assemblyPrefix.Length..].Replace('.', Path.DirectorySeparatorChar));
        return new ResourceManagerStringLocalizer(new SourceTextResourceManager(baseName, assembly, pathWithoutExtension), assembly, baseName, resourceNamesCache, logger);
    }

    private sealed class SourceTextResourceManager(string baseName, Assembly assembly, string pathWithoutExtension) : ResourceManager(baseName, assembly)
    {
        private readonly ConcurrentDictionary<string, SourceTexts> textsByPath = new();

        public override string? GetString(string name, CultureInfo? culture)
        {
            for (var current = culture ?? CultureInfo.CurrentUICulture; current.Name.Length > 0; current = current.Parent)
            {
                if (Read(pathWithoutExtension + "." + current.Name + ".resx")?.GetValueOrDefault(name) is { } translated)
                {
                    return translated;
                }
            }

            return Read(pathWithoutExtension + ".resx") is { } texts ? texts.GetValueOrDefault(name) : base.GetString(name, culture);
        }

        private Dictionary<string, string>? Read(string path)
        {
            var file = new FileInfo(path);
            if (!file.Exists)
            {
                return null;
            }

            if (textsByPath.TryGetValue(path, out var known) && known.WrittenAtUtc == file.LastWriteTimeUtc)
            {
                return known.Values;
            }

            var values = XDocument.Load(path).Root!.Elements("data")
                .ToDictionary(data => data.Attribute("name")!.Value, data => data.Element("value")?.Value ?? string.Empty, StringComparer.Ordinal);
            textsByPath[path] = new SourceTexts(file.LastWriteTimeUtc, values);
            return values;
        }
    }

    private sealed record SourceTexts(DateTime WrittenAtUtc, Dictionary<string, string> Values);
}
