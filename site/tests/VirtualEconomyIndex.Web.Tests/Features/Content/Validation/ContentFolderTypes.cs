using VirtualEconomyIndex.Web.Features.Content.FrontMatter;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>
/// Which <c>type</c> values each folder of <c>content/</c> holds, as the table of <c>content/README.md</c> section 1 lists them.
/// </summary>
internal static class ContentFolderTypes
{
    /// <summary>Owned by workstream GRO; section 1 names no type for it, so no type is checked there.</summary>
    public const string PressFolderName = "press";

    private static readonly Dictionary<string, ContentFileType[]> AllowedTypesByFolder =
        new Dictionary<string, ContentFileType[]>(StringComparer.Ordinal)
        {
            ["articles"] = [ContentFileType.Article, ContentFileType.Guide],
            ["glossary"] = [ContentFileType.Glossary],
            ["methodology"] = [ContentFileType.Methodology],
            ["marketplaces"] = [ContentFileType.Marketplace],
            ["updates"] = [ContentFileType.Update],
            ["statistics"] = [ContentFileType.Statistics],
            ["tools"] = [ContentFileType.Tool],
            ["authors"] = [ContentFileType.Author],
            ["legal"] = [ContentFileType.Legal],
            ["pages"] = [ContentFileType.Page],
        };

    public static bool IsKnownFolder(string folderName) =>
        folderName == PressFolderName || AllowedTypesByFolder.ContainsKey(folderName);

    public static bool TypeMatchesFolder(string folderName, ContentFileType type)
    {
        if (folderName == PressFolderName)
        {
            return true;
        }

        return AllowedTypesByFolder.TryGetValue(folderName, out var allowedTypes) && allowedTypes.Contains(type);
    }
}
