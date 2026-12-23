using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The rows-to-model step, without a database.</summary>
public sealed class TradeUpContractQueryRowTests
{
    [Theory]
    [InlineData("ak-47-redline.field-tested", true)]
    [InlineData("AK-47 | Redline (Field-Tested)", false)]
    [InlineData("ak-47-redline", false)]
    [InlineData("ak-47-redline.", false)]
    [InlineData("a.b.c", false)]
    public void Only_two_slugs_with_a_dot_are_read_as_slugs(string reference, bool expected)
    {
        Assert.Equal(expected, TradeUpContractQuery.SplitSlugs(reference) is not null);
    }

    [Fact]
    public void An_item_in_two_collections_counts_for_the_first_one()
    {
        var inputs = TradeUpContractQuery.BuildInputs(["skin.field-tested"], [Row("skin", 9, 3), Row("skin", 4, 3)]);

        Assert.Equal(4, Assert.Single(inputs).CollectionIdentifier);
    }

    [Fact]
    public void A_variant_without_an_exterior_or_a_float_range_is_left_out()
    {
        var inputs = TradeUpContractQuery.BuildInputs(
            ["agent.field-tested", "vanilla.field-tested"],
            [Row("agent", 1, 3, itemAttributes: null), Row("vanilla", 1, 3, exterior: null)]);

        Assert.Empty(inputs);
    }

    [Fact]
    public void Candidates_are_one_rarity_above_in_the_collection_of_the_input_and_never_repeat()
    {
        var inputs = TradeUpContractQuery.BuildInputs(["a.field-tested", "b.field-tested"], [Row("a", 1, 3), Row("b", 2, 4)]);

        var candidates = TradeUpContractQuery.BuildCandidates(
            inputs,
            [
                Row("right", 1, 4),
                Row("right", 1, 4, Exterior.MinimalWear, isStatTrak: true),
                Row("right", 1, 4, Exterior.FactoryNew, isSouvenir: true),
                Row("wrong-collection-for-this-rarity", 2, 4),
                Row("other-right", 2, 5),
                Row("souvenir-only", 2, 5, isSouvenir: true),
            ]);

        Assert.Equal(["right", "other-right"], candidates.Select(candidate => candidate.ItemSlug));
        Assert.Equal(
            [(Exterior.FieldTested, false), (Exterior.MinimalWear, true)],
            candidates[0].Variants.Select(variant => (variant.Exterior, variant.IsStatTrak)));
    }

    [Fact]
    public void A_candidate_without_a_float_range_stays_so_that_the_chances_of_the_others_are_right()
    {
        var inputs = TradeUpContractQuery.BuildInputs(["a.field-tested"], [Row("a", 1, 3)]);

        var candidates = TradeUpContractQuery.BuildCandidates(inputs, [Row("known", 1, 4), Row("unknown", 1, 4, itemAttributes: null)]);

        Assert.Equal(["known", "unknown"], candidates.Select(candidate => candidate.ItemSlug).Order());
        var unknown = candidates.Single(candidate => candidate.ItemSlug == "unknown");
        Assert.Equal((null, null), (unknown.MinimumFloat, unknown.MaximumFloat));
    }

    private static TradeUpContractRow Row(
        string itemSlug,
        int collectionIdentifier,
        short rarityRank,
        Exterior? exterior = Exterior.FieldTested,
        bool isStatTrak = false,
        bool isSouvenir = false,
        string? itemAttributes = """{"minimumFloat":0.1,"maximumFloat":0.7}""") =>
        new()
        {
            VariantSlug = "field-tested",
            VariantAttributesJson = GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(exterior, isStatTrak, isSouvenir)),
            ItemName = itemSlug,
            ItemSlug = itemSlug,
            ItemAttributesJson = itemAttributes,
            CollectionIdentifier = collectionIdentifier,
            RarityRank = rarityRank,
        };
}
