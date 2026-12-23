using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Configuration.Json;
using Microsoft.Extensions.FileProviders;

namespace VirtualEconomyIndex.Data.Composition;

/// <summary>
/// Reads every configuration fragment into one set of values; a later file wins over an earlier one. With one source per
/// file, each added file read all the others again and every options class looked through more than a hundred sources,
/// which took about half of the time the site needs to start.
/// </summary>
internal static class ConfigurationFragments
{
    public static IReadOnlyDictionary<string, string?> Read(string directoryPath, IEnumerable<string> fileNames)
    {
        using var fileProvider = new PhysicalFileProvider(directoryPath);
        var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var fileName in fileNames)
        {
            var source = new JsonConfigurationSource
            {
                FileProvider = fileProvider,
                Path = fileName,
                Optional = false,
                ReloadOnChange = false,
            };
            using var fragment = (ConfigurationRoot)new ConfigurationBuilder().Add(source).Build();
            var pairs = fragment.AsEnumerable().ToList();
            var parents = pairs
                .Select(pair => ConfigurationPath.GetParentPath(pair.Key))
                .OfType<string>()
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            // An object or a filled list is listed too, without a value of its own; only a real null is kept.
            foreach (var pair in pairs.Where(pair => pair.Value is not null || !parents.Contains(pair.Key)))
            {
                values[pair.Key] = pair.Value;
            }
        }

        return values;
    }
}
