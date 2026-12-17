#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// The share of one item in the expected value: its probability of being opened, its value
/// (<see langword="null"/> when no outcome of the item is priced) and probability × value.
/// An item without value has probability 0, because its share passes to the rest of its tier.
/// </summary>
public sealed record ContainerItemContribution(int ItemIdentifier, decimal Probability, decimal? Value, decimal Contribution);
