#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

public sealed record DefaultVariantCandidate(int VariantIdentifier, CounterStrike2VariantAttributes Attributes, int? LiquidityScore);
