namespace VirtualEconomyIndex.Web.Tests.Styles;

/// <summary>Finds folders of the repository from the test output folder.</summary>
internal static class RepositoryPaths
{
    private const string SolutionFileName = "VirtualEconomyIndex.slnx";

    /// <summary>The folder that holds <c>VirtualEconomyIndex.slnx</c>.</summary>
    public static string SiteDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, SolutionFileName)))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException(
            $"No folder above {AppContext.BaseDirectory} contains {SolutionFileName}.");
    }

    /// <summary>The <c>Styles</c> folder of the Web project.</summary>
    public static string StylesDirectory() =>
        Path.Combine(SiteDirectory(), "src", "VirtualEconomyIndex.Web", "Styles");
}
