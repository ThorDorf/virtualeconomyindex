namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>A category of the sample catalogue. <paramref name="ItemClassKey"/> is set when all items of the category share a class.</summary>
internal sealed record SampleCategory(string Path, string Name, string? ItemClassKey);
