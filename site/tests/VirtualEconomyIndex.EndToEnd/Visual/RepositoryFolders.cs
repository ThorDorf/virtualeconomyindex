namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>Folders of the source tree, found by walking up from the test output folder to <c>VirtualEconomyIndex.slnx</c>.</summary>
public static class RepositoryFolders
{
    private const string SolutionFileName = "VirtualEconomyIndex.slnx";
    private const string ProjectFolderName = "VirtualEconomyIndex.EndToEnd";

    /// <summary>The <c>site/</c> folder, which holds the solution file.</summary>
    public static string SiteFolder { get; } = FindSiteFolder();

    /// <summary>The repository root, the parent of <c>site/</c>.</summary>
    public static string RepositoryRoot => Directory.GetParent(SiteFolder)!.FullName;

    /// <summary>The source folder of this test project.</summary>
    public static string ProjectFolder => Path.Combine(SiteFolder, "tests", ProjectFolderName);

    /// <summary>Committed baselines: <c>Visual/Baselines/</c> in the source folder of this test project.</summary>
    public static string BaselinesFolder => Path.Combine(ProjectFolder, "Visual", "Baselines");

    /// <summary>Actual and difference images of failed comparisons: <c>TestResults/visual/</c> in the source folder of this test project.</summary>
    public static string VisualResultsFolder => Path.Combine(ProjectFolder, "TestResults", "visual");

    private static string FindSiteFolder()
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

        throw new InvalidOperationException($"The site folder (the one holding {SolutionFileName}) was not found above the test output folder.");
    }
}
