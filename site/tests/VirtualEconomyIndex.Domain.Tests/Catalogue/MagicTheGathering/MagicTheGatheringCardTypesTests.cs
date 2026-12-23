using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue.MagicTheGathering;

public sealed class MagicTheGatheringCardTypesTests
{
    [Theory]
    [InlineData("Creature — Elf Druid", "Creatures")]
    [InlineData("Legendary Creature — Human Wizard", "Creatures")]
    [InlineData("Artifact Creature — Golem", "Artifacts")]
    [InlineData("Instant", "Instants")]
    [InlineData("Tribal Instant — Goblin", "Instants")]
    [InlineData("Sorcery", "Sorceries")]
    [InlineData("Basic Land — Forest", "Lands")]
    [InlineData("Legendary Planeswalker — Jace", "Planeswalkers")]
    [InlineData("Enchantment — Aura", "Enchantments")]
    [InlineData("Creature — Human // Creature — Werewolf", "Creatures")]
    [InlineData("Battle — Siege", null)]
    [InlineData("", null)]
    public void TheFirstCardTypeGivesTheCategory(string typeLine, string? expected)
    {
        Assert.Equal(expected, MagicTheGatheringCardTypes.GetCategoryName(typeLine));
    }

    [Fact]
    public void ThePrintingHasOneNonFoilDimension()
    {
        var printing = new MagicTheGatheringPrinting("id", "m10", "Magic 2010", "146", MagicTheGatheringFinish.NonFoil, null);

        var dimension = Assert.Single(printing.GetDimensions());
        Assert.Equal("finish", dimension.DimensionKey);
        Assert.Equal("NonFoil", dimension.ValueKey);
    }

    [Fact]
    public void TheCardAttributesCompareByValueIncludingColours()
    {
        var left = new MagicTheGatheringCard("o", "Instant", "{R}", ["R"]);
        var right = new MagicTheGatheringCard("o", "Instant", "{R}", new List<string> { "R" });

        Assert.Equal(left, right);
        Assert.NotEqual(left, right with { Colours = ["U"] });
    }
}
