namespace VirtualEconomyIndex.Worker.Jobs.SitemapAssignmentJob;

/// <summary>
/// Hands out file names: fills the highest existing part of a base name up to <c>Sitemaps:MaximumUrlsPerFile</c>, then starts the next
/// part (SEO-5). Lower parts are never refilled, so an assigned name is never reused for a page that should be elsewhere. The fill of
/// a base name must be loaded from the stored names before the first name is taken.
/// </summary>
public sealed class SitemapFileAllocator(int maximumUrlsPerFile)
{
    private readonly Dictionary<string, SitemapFileFill> fills = new(StringComparer.Ordinal);

    /// <summary>True when <see cref="Load"/> has been called for the base name.</summary>
    public bool IsLoaded(string baseName) => fills.ContainsKey(baseName);

    /// <summary>Remembers the stored fill of a base name.</summary>
    public void Load(string baseName, SitemapFileFill fill)
    {
        fills[baseName] = fill;
    }

    /// <summary>The name of the file the next page of the base name goes into.</summary>
    public string Next(string baseName)
    {
        if (!fills.TryGetValue(baseName, out var fill))
        {
            throw new InvalidOperationException($"The fill of {baseName} was not loaded.");
        }

        fill = fill.HighestPart == 0 || fill.PagesInHighestPart >= maximumUrlsPerFile
            ? new SitemapFileFill(fill.HighestPart + 1, 1)
            : fill with { PagesInHighestPart = fill.PagesInHighestPart + 1 };
        fills[baseName] = fill;
        return SitemapFileNamer.FileName(baseName, fill.HighestPart);
    }
}
