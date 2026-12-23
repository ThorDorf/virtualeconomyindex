using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Data.Tests.Queries.Catalogue.HeroOutfitQuery;

[Trait("Category", "Unit")]
public sealed class KnownHeroSetsTests
{
    [Fact]
    public void Every_set_names_its_hero_and_at_least_one_part()
    {
        var sets = KnownHeroSets.Of("dota2").ToList();

        Assert.NotEmpty(sets);
        Assert.All(sets, set =>
        {
            Assert.NotEmpty(set.Hero);
            Assert.NotEmpty(set.SetName);
            Assert.All(set.Parts, Assert.NotEmpty);
        });
        Assert.Equal(sets.Count, sets.DistinctBy(set => (set.Hero, set.SetName)).Count());
        Assert.Contains(sets, set => set is { Hero: "Abaddon", SetName: "Dreadmist Dragoon" } && set.Parts.Count == 5);
        Assert.Empty(KnownHeroSets.Of("cs2"));
    }
}
