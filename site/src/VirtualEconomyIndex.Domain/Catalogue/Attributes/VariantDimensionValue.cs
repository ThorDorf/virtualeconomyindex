#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public sealed record VariantDimensionValue(string DimensionKey, string ValueKey, string Label, int SortOrder);
