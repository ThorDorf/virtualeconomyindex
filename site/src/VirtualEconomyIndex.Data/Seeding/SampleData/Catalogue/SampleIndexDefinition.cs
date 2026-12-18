namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// An index row of the sample catalogue. The slug is generated from <paramref name="SlugSourceName"/> (the name
/// without the product prefix <c>VEI</c>), because the slug of <c>VEI CS2 100</c> is <c>cs2-100</c> (decision POS-3).
/// </summary>
internal sealed record SampleIndexDefinition(short Identifier, string Name, string SlugSourceName);
