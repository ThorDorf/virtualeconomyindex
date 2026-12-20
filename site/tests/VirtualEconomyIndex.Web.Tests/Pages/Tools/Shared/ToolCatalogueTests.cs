using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

public sealed class ToolCatalogueTests
{
    [Fact]
    public void Tools_are_sorted_by_order_then_slug_and_filtered_by_game()
    {
        var catalogue = new ToolCatalogue(
        [
            new FakeToolDescriptor("cs2", "zeta", 2),
            new FakeToolDescriptor("cs2", "beta", 1),
            new FakeToolDescriptor("cs2", "alpha", 1),
            new FakeToolDescriptor("rust", "other", 0),
        ]);

        var slugs = catalogue.GetTools("cs2").Select(tool => tool.ToolSlug).ToList();

        Assert.Equal(["alpha", "beta", "zeta"], slugs);
        Assert.Empty(catalogue.GetTools("unknown"));
    }

    [Theory]
    [InlineData("cs2", "alpha", true)]
    [InlineData("cs2", "missing", false)]
    [InlineData("rust", "alpha", false)]
    public void Find_matches_both_slugs(string gameSlug, string toolSlug, bool expectedFound)
    {
        var catalogue = new ToolCatalogue([new FakeToolDescriptor("cs2", "alpha")]);

        var found = catalogue.Find(gameSlug, toolSlug);

        Assert.Equal(expectedFound, found is not null);
    }
}
