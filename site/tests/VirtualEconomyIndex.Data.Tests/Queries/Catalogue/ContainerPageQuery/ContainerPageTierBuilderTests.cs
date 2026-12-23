using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue;

public sealed class ContainerPageTierBuilderTests
{
    private static readonly DateTime CalculatedAtUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void ItemProbabilityIsTheDropProbabilityOrTheTierProbabilitySharedEqually()
    {
        var tiers = ContainerPageQuery.BuildTiers(
            [Tier(1, "MilSpec", 1, 0.7992m), Tier(2, "Covert", 2, 0.2008m)],
            [Content(10, "Alpha", 1), Content(11, "Bravo", 1), Content(12, "Charlie", 1), Content(20, "Delta", 2, dropProbability: 0.0001m)],
            []);

        Assert.Equal(["MilSpec", "Covert"], tiers.Select(tier => tier.RarityKey));
        Assert.All(tiers[0].Items, item => Assert.Equal(0.2664m, item.ItemProbability));
        Assert.Equal(0.0001m, Assert.Single(tiers[1].Items).ItemProbability);
    }

    [Fact]
    public void RarityWithContentsButNoOddsIsATierWithoutProbability()
    {
        var tiers = ContainerPageQuery.BuildTiers(
            [Tier(2, "Covert", 4, 1m)],
            [Content(10, "Alpha", 1), Content(20, "Bravo", 2), Content(30, "Without rarity", null)],
            []);

        Assert.Equal(["MilSpec", "Covert"], tiers.Select(tier => tier.RarityKey));
        Assert.Null(tiers[0].TierProbability);
        Assert.Null(Assert.Single(tiers[0].Items).ItemProbability);
        Assert.DoesNotContain(tiers.SelectMany(tier => tier.Items), item => item.Identifier == 30);
    }

    [Fact]
    public void PriceRangeSpansThePricedVariantsAndIsNullWhenNoneIsPriced()
    {
        var tiers = ContainerPageQuery.BuildTiers(
            [Tier(1, "MilSpec", 1, 1m)],
            [Content(10, "Alpha", 1), Content(11, "Bravo", 1)],
            [Variant(10, 100, 2.50m), Variant(10, 101, null), Variant(10, 102, 0.75m), Variant(11, 110, null)]);

        var priced = tiers[0].Items[0];
        Assert.Equal(3, priced.Variants.Count);
        Assert.Equal(0.75m, priced.LowestVariantPrice!.Amount);
        Assert.Equal(2.50m, priced.HighestVariantPrice!.Amount);
        Assert.Null(priced.LowestVariantPrice.MarketplaceName);
        Assert.Equal("USD", priced.HighestVariantPrice.CurrencyCode);

        var unpriced = tiers[0].Items[1];
        Assert.Null(unpriced.LowestVariantPrice);
        Assert.Null(unpriced.HighestVariantPrice);
        Assert.Null(Assert.Single(unpriced.Variants).ReferencePriceAmount);
    }

    [Fact]
    public void ASouvenirCountsForAPackageOnly()
    {
        var souvenir = new ContainerPageVariantRow
        {
            ItemIdentifier = 10,
            Identifier = 101,
            Label = "Souvenir Battle-Scarred",
            AttributesJson = GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(Exterior.BattleScarred, IsStatTrak: false, IsSouvenir: true)),
            ReferencePrice = 1000m,
            CalculatedAtUtc = CalculatedAtUtc,
        };
        ContainerPageVariantRow[] rows = [Variant(10, 100, 0.05m), souvenir];

        Assert.Equal([100], ContainerPageQuery.WhatCanDrop(ContainerType.Case, rows).Select(row => row.Identifier));
        Assert.Equal([100, 101], ContainerPageQuery.WhatCanDrop(ContainerType.Package, rows).Select(row => row.Identifier));
    }

    private static ContainerPageTierRow Tier(short rarityIdentifier, string rarityKey, short sortOrder, decimal probability) =>
        new()
        {
            RarityIdentifier = rarityIdentifier,
            RarityKey = rarityKey,
            RarityName = rarityKey,
            RarityColourHex = "#000000",
            SortOrder = sortOrder,
            Probability = probability,
        };

    private static ContainerPageContentRow Content(int itemIdentifier, string name, short? rarityIdentifier, decimal? dropProbability = null) =>
        new()
        {
            ItemIdentifier = itemIdentifier,
            Name = name,
            Slug = name.ToLowerInvariant().Replace(' ', '-'),
            DropProbability = dropProbability,
            RarityIdentifier = rarityIdentifier,
            RarityKey = rarityIdentifier switch { 1 => "MilSpec", 2 => "Covert", _ => null },
            RarityName = rarityIdentifier switch { 1 => "Mil-Spec", 2 => "Covert", _ => null },
            RarityColourHex = rarityIdentifier is null ? null : "#000000",
            RaritySortOrder = rarityIdentifier switch { 1 => (short)1, 2 => (short)4, _ => null },
        };

    private static ContainerPageVariantRow Variant(int itemIdentifier, int identifier, decimal? referencePrice) =>
        new()
        {
            ItemIdentifier = itemIdentifier,
            Identifier = identifier,
            Label = $"Variant {identifier}",
            ReferencePrice = referencePrice,
            CalculatedAtUtc = referencePrice is null ? null : CalculatedAtUtc,
        };
}
