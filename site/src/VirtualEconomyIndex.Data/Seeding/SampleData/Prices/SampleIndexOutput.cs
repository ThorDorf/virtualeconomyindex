using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Data.Seeding;

internal sealed record SampleIndexOutput(
    IReadOnlyList<IndexConstituent> Constituents,
    IReadOnlyList<IndexValue> Values,
    decimal CurrentValue,
    decimal PreviousCloseValue);
