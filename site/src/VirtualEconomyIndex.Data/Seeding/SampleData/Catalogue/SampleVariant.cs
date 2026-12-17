using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Seeding;

/// <summary>One variant of a <see cref="SampleItem"/>, in the order of the item page.</summary>
internal sealed record SampleVariant(
    string Label,
    string MarketHashName,
    CounterStrike2VariantAttributes Attributes,
    decimal BasePrice,
    short SortOrder);
