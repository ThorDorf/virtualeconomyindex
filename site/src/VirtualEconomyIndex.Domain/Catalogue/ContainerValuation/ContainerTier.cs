#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>One tier of a container: the chance of opening any item of the tier, and its items.</summary>
public sealed record ContainerTier(decimal Probability, IReadOnlyList<ContainerItem> Items);
