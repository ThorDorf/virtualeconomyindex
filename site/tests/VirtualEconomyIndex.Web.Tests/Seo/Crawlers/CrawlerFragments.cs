namespace VirtualEconomyIndex.Web.Tests.Seo.Crawlers;

/// <summary>Finds a configuration fragment of the Web project from the test output folder.</summary>
public static class CrawlerFragments
{
    public static string Path(string fileName)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = System.IO.Path.Combine(directory.FullName, "src", "VirtualEconomyIndex.Web", "Configuration", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException($"The configuration fragment {fileName} was not found above {AppContext.BaseDirectory}.");
    }
}
