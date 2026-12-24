namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>
/// The hero sets of the embedded file <c>known-hero-sets.txt</c>: the parts of a set never change, so a new site need not wait
/// until its import has read the market page of a part. One line per set: game, hero, set and parts, separated by tabs, the parts by a bar.
/// </summary>
internal static class KnownHeroSets
{
    private const string ResourceName = "VirtualEconomyIndex.Data.Queries.Catalogue.known-hero-sets.txt";

    private static readonly Lazy<ILookup<string, (string Hero, string SetName, IReadOnlyList<string> Parts)>> Sets = new(Read);

    public static IEnumerable<(string Hero, string SetName, IReadOnlyList<string> Parts)> Of(string gameSlug) => Sets.Value[gameSlug];

    private static ILookup<string, (string Hero, string SetName, IReadOnlyList<string> Parts)> Read()
    {
        using var stream = typeof(KnownHeroSets).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded file {ResourceName} is missing.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd()
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.StartsWith('#'))
            .Select(line => line.TrimEnd('\r').Split('\t'))
            .ToLookup(fields => fields[0], fields => (fields[1], fields[2], (IReadOnlyList<string>)fields[3].Split('|')), StringComparer.Ordinal);
    }
}
