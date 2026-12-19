using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Redirect;

public sealed class AffiliatePlacementParserTests
{
    [Theory]
    [InlineData("ComparisonTable", AffiliatePlacement.ComparisonTable)]
    [InlineData("ItemSummary", AffiliatePlacement.ItemSummary)]
    [InlineData("MarketplaceProfile", AffiliatePlacement.MarketplaceProfile)]
    [InlineData("FeaturedModule", AffiliatePlacement.FeaturedModule)]
    [InlineData("Newsletter", AffiliatePlacement.Newsletter)]
    [InlineData("Tool", AffiliatePlacement.Tool)]
    [InlineData("comparisontable", AffiliatePlacement.Unknown)]
    [InlineData("Unknown", AffiliatePlacement.Unknown)]
    [InlineData("1", AffiliatePlacement.Unknown)]
    [InlineData("Sidebar", AffiliatePlacement.Unknown)]
    [InlineData("", AffiliatePlacement.Unknown)]
    [InlineData(null, AffiliatePlacement.Unknown)]
    public void Accepts_the_six_placements_of_rule_1_and_nothing_else(string? value, AffiliatePlacement expected)
    {
        Assert.Equal(expected, AffiliatePlacementParser.Parse(value));
    }

    [Fact]
    public void The_enumeration_has_the_six_placements_and_unknown()
    {
        Assert.Equal(
            ["Unknown", "ComparisonTable", "ItemSummary", "MarketplaceProfile", "FeaturedModule", "Newsletter", "Tool"],
            Enum.GetNames<AffiliatePlacement>());
    }
}
