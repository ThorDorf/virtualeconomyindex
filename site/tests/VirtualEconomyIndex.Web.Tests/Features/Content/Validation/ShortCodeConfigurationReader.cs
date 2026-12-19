using System.Text.Json;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>Reads <c>Content:ShortCodes:KnownNames</c> from the configuration fragment <c>Configuration/Web.ContentShortCodes.json</c>.</summary>
internal static class ShortCodeConfigurationReader
{
    public static IReadOnlySet<string> ReadKnownNames(string configurationPath)
    {
        using var stream = File.OpenRead(configurationPath);
        using var document = JsonDocument.Parse(stream);
        var knownNames = document.RootElement
            .GetProperty("Content")
            .GetProperty("ShortCodes")
            .GetProperty("KnownNames")
            .EnumerateArray()
            .Select(element => element.GetString() ?? throw new InvalidDataException($"A known short code name in '{configurationPath}' is null."))
            .ToHashSet(StringComparer.Ordinal);
        return knownNames;
    }

    public static IReadOnlySet<string> ReadRepositoryKnownNames() => ReadKnownNames(ContentFolderLocator.ShortCodeConfigurationPath);
}
