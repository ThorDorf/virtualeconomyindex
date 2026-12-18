namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>
/// One item of the sample catalogue. <paramref name="BasePrice"/> is the United States dollar price of the
/// Field-Tested variant (of the only variant for an item without exteriors); the price part derives every variant's
/// price with <see cref="SampleCatalogue.GetVariantBasePrice"/>.
/// </summary>
internal sealed record SampleItem(
    string SourceKey,
    string Name,
    string ClassKey,
    string CategoryPath,
    string? RarityKey,
    string? WeaponName,
    string? FinishName,
    decimal? MinimumFloat,
    decimal? MaximumFloat,
    decimal BasePrice,
    SampleMarketplaceCoverage Coverage,
    DateOnly ReleasedOn)
{
    public bool HasExteriors => MinimumFloat.HasValue && MaximumFloat.HasValue;
}
