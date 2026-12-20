namespace VirtualEconomyIndex.Worker.Jobs.ContainerValuationJob;

/// <summary>
/// A container with the default variants of its own item and of its key item. <paramref name="KeyItemIdentifier"/> is null
/// when the container has no key item.
/// </summary>
public sealed record ContainerValuationContainer(
    int ContainerIdentifier,
    int ItemIdentifier,
    int? VariantIdentifier,
    int? KeyItemIdentifier,
    int? KeyVariantIdentifier,
    string? AttributesJson);

/// <summary>One content item of a container, with the attributes JSON of the item (the float range) and its explicit odds.</summary>
public sealed record ContainerValuationContent(
    int ContainerIdentifier,
    int ItemIdentifier,
    short? RarityIdentifier,
    decimal? DropProbability,
    string? ItemAttributesJson);

/// <summary>The probability of one rarity tier of a container (<c>container_rarity_odds</c>).</summary>
public sealed record ContainerValuationRarityOdds(int ContainerIdentifier, short RarityIdentifier, decimal Probability);

/// <summary>
/// A variant with its reference price and its newest daily close with a price. <paramref name="CloseDate"/> is null when the
/// variant has no close.
/// </summary>
public sealed record ContainerValuationVariant(
    int VariantIdentifier,
    int ItemIdentifier,
    string? AttributesJson,
    decimal? ReferencePrice,
    DateOnly? CloseDate,
    decimal? ClosePrice);

/// <summary>Everything <see cref="ContainerValuationJob"/> reads, so the calculation needs no database.</summary>
public sealed record ContainerValuationInput(
    IReadOnlyList<ContainerValuationContainer> Containers,
    IReadOnlyList<ContainerValuationContent> Contents,
    IReadOnlyList<ContainerValuationRarityOdds> RarityOdds,
    IReadOnlyList<ContainerValuationVariant> Variants);

/// <summary>One row of <c>container_valuation_daily</c> to write.</summary>
public sealed record ContainerValuationRow(
    int ContainerIdentifier,
    DateOnly ValuationDate,
    decimal ExpectedValue,
    decimal OpeningCost,
    decimal ReturnRatio,
    decimal PricedContentShare,
    DateTime CalculatedAtUtc);
