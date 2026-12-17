#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// One item of a container tier. <paramref name="ExplicitProbability"/> is the item's published drop
/// probability, when there is one; it is used as the item's weight only when every item of the tier has one.
/// </summary>
public sealed record ContainerItem(int ItemIdentifier, decimal? ExplicitProbability, IReadOnlyList<ContainerOutcome> Outcomes);
