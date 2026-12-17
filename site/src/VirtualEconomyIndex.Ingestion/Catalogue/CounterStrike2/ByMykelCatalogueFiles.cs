namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>The files of the data set that the client downloads (data sources section 2.1) and what each becomes.</summary>
internal static class ByMykelCatalogueFiles
{
    public const string Skins = "skins.json";
    public const string Variants = "skins_not_grouped.json";
    public const string Containers = "crates.json";
    public const string Collections = "collections.json";
    public const string Keys = "keys.json";

    /// <summary>The files that become <see cref="CatalogueSimpleItem"/>, with their item class.</summary>
    public static readonly IReadOnlyList<(string FileName, string ItemClassKey)> SimpleItemFiles =
    [
        ("stickers.json", CatalogueItemClassKeys.Sticker),
        ("agents.json", CatalogueItemClassKeys.Agent),
        ("keychains.json", CatalogueItemClassKeys.Charm),
        (Keys, CatalogueItemClassKeys.Key),
        ("patches.json", CatalogueItemClassKeys.Patch),
        ("music_kits.json", CatalogueItemClassKeys.MusicKit),
        ("graffiti.json", CatalogueItemClassKeys.Graffiti),
    ];

    /// <summary>Every file, in file-name order (the order of the content hash).</summary>
    public static readonly IReadOnlyList<string> All = BuildAll();

    private static string[] BuildAll()
    {
        List<string> names = [Skins, Variants, Containers, Collections];
        names.AddRange(SimpleItemFiles.Select(file => file.FileName));
        names.Sort(StringComparer.Ordinal);
        return [.. names];
    }
}
