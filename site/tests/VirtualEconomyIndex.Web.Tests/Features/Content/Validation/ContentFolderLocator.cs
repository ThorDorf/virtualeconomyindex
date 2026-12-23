namespace VirtualEconomyIndex.Web.Tests.Features.Content.Validation;

/// <summary>
/// Finds the repository's <c>content/</c> folder and the configuration fragment of the short codes by walking up from
/// the test assembly to the folder that holds <c>site/VirtualEconomyIndex.slnx</c>.
/// </summary>
internal static class ContentFolderLocator
{
    private const string SolutionRelativePath = "site/VirtualEconomyIndex.slnx";
    private const string ContentFolderName = "content";
    private const string ShortCodeConfigurationRelativePath = "site/src/VirtualEconomyIndex.Web/Configuration/Web.ContentShortCodes.json";

    public static string RepositoryRoot => FindRepositoryRoot(AppContext.BaseDirectory);

    public static string ContentDirectory => Path.Combine(RepositoryRoot, ContentFolderName);

    public static string ShortCodeConfigurationPath => Path.Combine(RepositoryRoot, ShortCodeConfigurationRelativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>The file in <c>wwwroot</c> behind an address such as <c>/images/objects/coin-gold-256.webp</c>.</summary>
    public static string StaticFilePath(string address) =>
        Path.Combine(RepositoryRoot, "site", "src", "VirtualEconomyIndex.Web", "wwwroot", address.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));

    public static string FindRepositoryRoot(string startingDirectory)
    {
        var directory = new DirectoryInfo(startingDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionRelativePath.Replace('/', Path.DirectorySeparatorChar))))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException($"No folder above '{startingDirectory}' holds {SolutionRelativePath}.");
    }
}
