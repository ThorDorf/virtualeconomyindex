#pragma warning disable IDE0130
namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// One priced outcome of a container item, for example one variant of the item.
/// <paramref name="Probability"/> is the chance of this outcome within its item (0 to 1);
/// <paramref name="Price"/> is <see langword="null"/> when the outcome has no price.
/// </summary>
public sealed record ContainerOutcome(int VariantIdentifier, decimal Probability, decimal? Price);
