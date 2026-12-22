using System.Security.Cryptography;
using System.Text.Json;

namespace VirtualEconomyIndex.Ingestion.Catalogue.CounterStrike2;

/// <summary>The lists parsed from the files and the record count of each file.</summary>
internal sealed record ParsedCatalogue(
    IReadOnlyList<CatalogueSkin> Skins,
    IReadOnlyList<CatalogueVariant> Variants,
    IReadOnlyList<CatalogueContainer> Containers,
    IReadOnlyList<CatalogueCollection> Collections,
    IReadOnlyList<CatalogueSimpleItem> SimpleItems,
    IReadOnlyDictionary<string, int> RecordCounts);

/// <summary>What <see cref="ByMykelCatalogueParser.MergeDuplicateMarketHashNames"/> did.</summary>
internal sealed record MarketHashNameMerge(ParsedCatalogue Catalogue, int NamesWithDuplicates, int RecordsDropped);

/// <summary>Pure parsing, mapping, hashing and validation of the downloaded files.</summary>
internal static class ByMykelCatalogueParser
{
    /// <summary>The source type that is a case.</summary>
    private const string CaseSourceType = "Case";

    private static readonly JsonSerializerOptions SerializerOptions = new() { PropertyNameCaseInsensitive = false };

    /// <summary>Lower-case hexadecimal SHA-256 over the bytes of every file in file-name order.</summary>
    public static string ComputeContentHash(IReadOnlyDictionary<string, byte[]> filesByName)
    {
        ArgumentNullException.ThrowIfNull(filesByName);

        using IncrementalHash hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (string fileName in filesByName.Keys.Order(StringComparer.Ordinal))
        {
            hash.AppendData(filesByName[fileName]);
        }

        return Convert.ToHexStringLower(hash.GetHashAndReset());
    }

    /// <summary>Parses every file. Throws <see cref="JsonException"/> or <see cref="InvalidDataException"/> when a file is not a JSON array of objects.</summary>
    public static ParsedCatalogue Parse(IReadOnlyDictionary<string, byte[]> filesByName)
    {
        ArgumentNullException.ThrowIfNull(filesByName);

        Dictionary<string, int> recordCounts = [];

        // Each file is mapped before the next one is read, so that only one file's raw records are in memory at a time.
        List<CatalogueSkin> skins = [.. ReadArray<RawSkin>(filesByName, ByMykelCatalogueFiles.Skins, recordCounts).Select(MapSkin)];
        List<CatalogueVariant> variants = [.. ReadArray<RawVariant>(filesByName, ByMykelCatalogueFiles.Variants, recordCounts).Select(MapVariant)];
        List<CatalogueCollection> collections = [.. ReadArray<RawCollection>(filesByName, ByMykelCatalogueFiles.Collections, recordCounts).Select(MapCollection)];

        List<CatalogueSimpleItem> simpleItems = [];
        Dictionary<string, string> keyByContainer = new(StringComparer.Ordinal);
        foreach ((string fileName, string itemClassKey) in ByMykelCatalogueFiles.SimpleItemFiles)
        {
            foreach (RawSimpleItem raw in ReadArray<RawSimpleItem>(filesByName, fileName, recordCounts))
            {
                simpleItems.Add(MapSimpleItem(raw, itemClassKey));
                if (itemClassKey == CatalogueItemClassKeys.Key && raw.Id is not null)
                {
                    foreach (string containerSourceKey in Keys(raw.Crates))
                    {
                        keyByContainer.TryAdd(containerSourceKey, raw.Id);
                    }
                }
            }
        }

        List<CatalogueContainer> containers =
            [.. ReadArray<RawCrate>(filesByName, ByMykelCatalogueFiles.Containers, recordCounts).Select(raw => MapContainer(raw, keyByContainer))];
        return new ParsedCatalogue(skins, variants, containers, collections, simpleItems, recordCounts);
    }

    /// <summary>
    /// The reasons a parsed catalogue must not replace the last good copy: a skin without a source key or name, a variant
    /// of an unknown skin, an empty core file, or a file that shrank by more than
    /// <paramref name="maximumShrinkPercent"/> against <paramref name="previousRecordCounts"/>.
    /// </summary>
    public static IReadOnlyList<string> Validate(
        ParsedCatalogue catalogue,
        IReadOnlyDictionary<string, int>? previousRecordCounts,
        int maximumShrinkPercent)
    {
        ArgumentNullException.ThrowIfNull(catalogue);

        List<string> problems = [];

        if (catalogue.Skins.Count == 0)
        {
            problems.Add($"{ByMykelCatalogueFiles.Skins} has no records.");
        }

        if (catalogue.Variants.Count == 0)
        {
            problems.Add($"{ByMykelCatalogueFiles.Variants} has no records.");
        }

        int skinsWithoutKeyOrName = catalogue.Skins.Count(skin => string.IsNullOrWhiteSpace(skin.SourceKey) || string.IsNullOrWhiteSpace(skin.Name));
        if (skinsWithoutKeyOrName > 0)
        {
            problems.Add($"{skinsWithoutKeyOrName} skin records have no source key or no name.");
        }

        HashSet<string> skinKeys = [.. catalogue.Skins.Select(skin => skin.SourceKey)];
        int variantsOfUnknownSkins = catalogue.Variants.Count(variant => !skinKeys.Contains(variant.SkinSourceKey));
        if (variantsOfUnknownSkins > 0)
        {
            problems.Add($"{variantsOfUnknownSkins} variants refer to a skin that {ByMykelCatalogueFiles.Skins} does not contain.");
        }

        if (previousRecordCounts is not null)
        {
            foreach ((string fileName, int previousCount) in previousRecordCounts)
            {
                if (catalogue.RecordCounts.TryGetValue(fileName, out int newCount)
                    && previousCount > 0
                    && (long)newCount * 100 < (long)previousCount * (100 - maximumShrinkPercent))
                {
                    problems.Add($"{fileName} shrank from {previousCount} to {newCount} records.");
                }
            }
        }

        return problems;
    }

    /// <summary>
    /// Keeps the first variant in file order for each non-null market hash name and drops the later ones (decision DATA-8).
    /// Variants without a market hash name are never merged; skins are left untouched, so a skin whose variants were
    /// all dropped stays in the skin list.
    /// </summary>
    public static MarketHashNameMerge MergeDuplicateMarketHashNames(ParsedCatalogue catalogue)
    {
        ArgumentNullException.ThrowIfNull(catalogue);

        HashSet<string> seenNames = new(StringComparer.Ordinal);
        HashSet<string> duplicatedNames = new(StringComparer.Ordinal);
        List<CatalogueVariant> kept = new(catalogue.Variants.Count);
        int recordsDropped = 0;
        foreach (CatalogueVariant variant in catalogue.Variants)
        {
            if (variant.MarketHashName is null || seenNames.Add(variant.MarketHashName))
            {
                kept.Add(variant);
                continue;
            }

            duplicatedNames.Add(variant.MarketHashName);
            recordsDropped++;
        }

        return new MarketHashNameMerge(catalogue with { Variants = kept }, duplicatedNames.Count, recordsDropped);
    }

    private static List<T> ReadArray<T>(IReadOnlyDictionary<string, byte[]> filesByName, string fileName, Dictionary<string, int> recordCounts)
        where T : class
    {
        if (!filesByName.TryGetValue(fileName, out byte[]? bytes))
        {
            throw new InvalidDataException($"The file {fileName} is missing.");
        }

        List<T?>? records = JsonSerializer.Deserialize<List<T?>>(bytes, SerializerOptions);
        if (records is null || records.Contains(null))
        {
            throw new InvalidDataException($"The file {fileName} is not an array of objects.");
        }

        recordCounts[fileName] = records.Count;
        return records!;
    }

    private static List<string> Keys(IEnumerable<RawNamedReference?>? references) =>
        [.. (references ?? []).Select(reference => reference?.Id).Where(id => !string.IsNullOrWhiteSpace(id)).Select(id => id!)];

    private static CatalogueSkin MapSkin(RawSkin raw) => new(
        raw.Id ?? string.Empty,
        raw.Name ?? string.Empty,
        raw.Weapon?.Id,
        raw.Weapon?.Name,
        raw.Category?.Id,
        raw.Category?.Name,
        raw.Pattern?.Name,
        raw.Rarity?.Id,
        raw.Rarity?.Name,
        raw.MinimumFloat,
        raw.MaximumFloat,
        raw.HasStatTrak,
        raw.HasSouvenir,
        raw.Image,
        Keys(raw.Collections),
        Keys(raw.Crates));

    private static CatalogueVariant MapVariant(RawVariant raw) => new(
        raw.Id ?? string.Empty,
        raw.SkinId ?? string.Empty,
        raw.Name ?? string.Empty,
        string.IsNullOrWhiteSpace(raw.MarketHashName) ? null : raw.MarketHashName,
        raw.Wear?.Name,
        raw.IsStatTrak,
        raw.IsSouvenir,
        raw.IsGenuine,
        raw.Phase,
        raw.MinimumFloat,
        raw.MaximumFloat,
        raw.Image);

    private static CatalogueContainer MapContainer(RawCrate raw, Dictionary<string, string> keyByContainer)
    {
        string sourceKey = raw.Id ?? string.Empty;
        List<CatalogueContainerContent> contents = [];
        contents.AddRange(MapContents(raw.Contains, isSpecialItem: false));
        contents.AddRange(MapContents(raw.ContainsRare, isSpecialItem: true));

        return new CatalogueContainer(
            sourceKey,
            raw.Name ?? string.Empty,
            raw.Type,
            MapContainerType(raw.Type, raw.Name),
            string.IsNullOrWhiteSpace(raw.MarketHashName) ? null : raw.MarketHashName,
            keyByContainer.GetValueOrDefault(sourceKey),
            raw.Rarity?.Id,
            raw.FirstSaleDate,
            raw.Image,
            contents);
    }

    private static IEnumerable<CatalogueContainerContent> MapContents(List<RawContent?>? contents, bool isSpecialItem) =>
        (contents ?? [])
            .Where(content => content?.Id is not null)
            .Select(content => new CatalogueContainerContent(content!.Id!, content.Name ?? string.Empty, content.Rarity?.Id, content.Rarity?.Name, isSpecialItem));

    /// <summary>
    /// The source type <c>Case</c> is a case; a type that names Souvenir is a package; a record without a type is a
    /// terminal when its name says so and a package otherwise; every other type (sticker, autograph and patch capsules,
    /// pins, music kit boxes, graffiti boxes) is a capsule.
    /// </summary>
    private static CatalogueContainerType MapContainerType(string? sourceType, string? name)
    {
        if (string.Equals(sourceType, CaseSourceType, StringComparison.Ordinal))
        {
            return CatalogueContainerType.Case;
        }

        if (sourceType is null)
        {
            return name?.Contains("Terminal", StringComparison.Ordinal) == true ? CatalogueContainerType.Terminal : CatalogueContainerType.Package;
        }

        return sourceType.Contains("Souvenir", StringComparison.Ordinal) ? CatalogueContainerType.Package : CatalogueContainerType.Capsule;
    }

    private static CatalogueCollection MapCollection(RawCollection raw) => new(
        raw.Id ?? string.Empty,
        raw.Name ?? string.Empty,
        raw.ReleaseDate,
        raw.Image,
        [.. (raw.Contains ?? []).Where(content => content?.Id is not null).Select(content => content!.Id!)],
        Keys(raw.Crates));

    private static CatalogueSimpleItem MapSimpleItem(RawSimpleItem raw, string itemClassKey) => new(
        itemClassKey,
        raw.Id ?? string.Empty,
        raw.Name ?? string.Empty,
        string.IsNullOrWhiteSpace(raw.MarketHashName) ? null : raw.MarketHashName,
        raw.Rarity?.Id,
        raw.Rarity?.Name,
        raw.Image,
        Keys(raw.Collections),
        Keys(raw.Crates));
}
