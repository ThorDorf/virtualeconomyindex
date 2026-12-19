namespace VirtualEconomyIndex.Web.Features.Content.Documents;

/// <summary>Finds the full path of the content folder from <see cref="ContentOptions.RootDirectory"/> and the host environment.</summary>
public static class ContentRootDirectoryLocator
{
    private const string MarkerFileName = "README.md";

    /// <summary>
    /// Returns <see cref="ContentOptions.RootDirectory"/> resolved against the content root. When that folder does not exist
    /// and the environment is Development, returns the folder of the same relative name inside the nearest ancestor of
    /// the content root whose folder of that name holds <c>README.md</c> (the repository's <c>content/</c> folder). When
    /// nothing is found the resolved path is returned anyway, so that every file under it is simply missing.
    /// </summary>
    public static string Locate(ContentOptions options, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);

        var configured = Path.GetFullPath(options.RootDirectory, environment.ContentRootPath);
        if (Directory.Exists(configured) || !environment.IsDevelopment() || Path.IsPathRooted(options.RootDirectory))
        {
            return configured;
        }

        var directory = new DirectoryInfo(environment.ContentRootPath);
        while (directory is not null)
        {
            var candidate = Path.GetFullPath(options.RootDirectory, directory.FullName);
            if (File.Exists(Path.Combine(candidate, MarkerFileName)))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        return configured;
    }
}
