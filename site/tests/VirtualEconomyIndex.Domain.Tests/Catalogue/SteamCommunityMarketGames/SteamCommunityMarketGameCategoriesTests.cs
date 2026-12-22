using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Slugs;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue.SteamCommunityMarketGames;

public sealed class SteamCommunityMarketGameCategoriesTests
{
    [Theory]
    [InlineData("Tempered AK47", "Weapons")]
    [InlineData("Blackout Hoodie", "Clothing and armour")]
    [InlineData("Neon Garage Door", "Building and furniture")]
    [InlineData("Bear Rug", "Building and furniture")]
    [InlineData("Glory Hatchet", "Harvesting tools")]
    [InlineData("Shamrock", null)]
    [InlineData("Big Grin", null)]
    [InlineData("", null)]
    public void RustReadsTheKindFromTheEndOfTheName(string itemName, string? expected) =>
        Assert.Equal(expected, RustItemCategories.GetCategoryName(itemName));

    [Theory]
    [InlineData("Rare Wearable", "Wearables")]
    [InlineData("Immortal Treasure", "Treasures")]
    [InlineData("Common Loading Screen", "Interface")]
    [InlineData("Mythical Courier", "Couriers")]
    [InlineData("Rare Unknown Kind", null)]
    [InlineData(null, null)]
    public void Dota2ReadsTheKindFromTheEndOfTheType(string? itemType, string? expected) =>
        Assert.Equal(expected, Dota2ItemCategories.GetCategoryName(itemType));

    [Theory]
    [InlineData("Level 10 Shield", "Weapons")]
    [InlineData("Strange Rocket Launcher - Kills: 0", "Weapons")]
    [InlineData("Level 20 Hat", "Cosmetics")]
    [InlineData("Level 5 Tool", "Keys and tools")]
    [InlineData("War Paint", "War paints")]
    [InlineData("Level 1 Something Else", null)]
    [InlineData(null, null)]
    public void TeamFortress2ReadsTheKindFromTheEndOfTheType(string? itemType, string? expected) =>
        Assert.Equal(expected, TeamFortress2ItemCategories.GetCategoryName(itemType));

    [Fact]
    public void NoCategorySlugIsReservedOrUsedTwice()
    {
        foreach (var categoryNames in new[] { RustItemCategories.CategoryNames, Dota2ItemCategories.CategoryNames, TeamFortress2ItemCategories.CategoryNames })
        {
            var slugs = categoryNames.Select(name => SlugGenerator.Generate(name, "ItemCategory", 1)).ToList();

            Assert.Equal(slugs.Count, slugs.Distinct().Count());
            Assert.DoesNotContain(slugs, SlugGenerator.IsReservedTopLevelCategorySlug);
        }
    }

    [Fact]
    public void ItemAttributesSurviveSerialisation()
    {
        var attributes = new TeamFortress2ItemAttributes("Level 10 Shield");

        Assert.Equal(attributes, GameAttributeSerializer.Deserialize<TeamFortress2ItemAttributes>(GameAttributeSerializer.Serialize(attributes)));
    }
}
