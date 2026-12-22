using VirtualEconomyIndex.Web.Pages.Collections.Collection;
using static VirtualEconomyIndex.Web.Tests.Pages.Collections.Collection.CollectionTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Collections.Collection;

public sealed class TradeUpPathBuilderTests
{
    [Fact]
    public void Each_path_starts_at_the_cheapest_priced_input_and_lists_the_priced_outcomes_one_tier_above()
    {
        var paths = TradeUpPathBuilder.Build(
        [
            Tier("Covert", Item(1, "a", 90m)),
            Tier("Classified", Item(2, "b", 12m), Item(3, "c", 8m)),
            Tier("Restricted", Item(4, "d", 2m)),
        ]);

        Assert.Equal(["Restricted", "Classified"], paths.Select(path => path.InputRarityName));
        Assert.Equal(["Classified", "Covert"], paths.Select(path => path.OutcomeRarityName));
        Assert.Equal("c", paths[1].Input.Slug);
        Assert.Equal(["b", "c"], paths[0].Outcomes.Select(item => item.Slug));
    }

    [Fact]
    public void The_top_tier_has_no_path_of_its_own()
    {
        Assert.Empty(TradeUpPathBuilder.Build([Tier("Covert", Item(1, "a", 90m))]));
        Assert.Empty(TradeUpPathBuilder.Build([]));
    }

    [Fact]
    public void Unpriced_items_are_skipped_as_inputs_and_as_outcomes()
    {
        var paths = TradeUpPathBuilder.Build(
        [
            Tier("Covert", Item(1, "a", null), Item(2, "b", 90m)),
            Tier("Classified", Item(3, "c", null), Item(4, "d", 8m)),
        ]);

        var path = Assert.Single(paths);
        Assert.Equal("d", path.Input.Slug);
        Assert.Equal(["b"], path.Outcomes.Select(item => item.Slug));
    }

    [Fact]
    public void A_tier_without_a_priced_input_or_without_a_priced_outcome_has_no_path()
    {
        Assert.Empty(TradeUpPathBuilder.Build([Tier("Covert", Item(1, "a", 90m)), Tier("Classified", Item(2, "b", null))]));
        Assert.Empty(TradeUpPathBuilder.Build([Tier("Covert", Item(1, "a", null)), Tier("Classified", Item(2, "b", 8m))]));
    }
}
