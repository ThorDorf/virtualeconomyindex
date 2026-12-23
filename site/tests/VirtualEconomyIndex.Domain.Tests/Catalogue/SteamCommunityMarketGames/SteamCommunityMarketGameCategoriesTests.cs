using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Slugs;

namespace VirtualEconomyIndex.Domain.Tests.Catalogue.SteamCommunityMarketGames;

public sealed class SteamCommunityMarketGameCategoriesTests
{
    [Theory]
    [InlineData("Tempered AK47", "AK47u", "Weapon", "Weapons")]
    [InlineData("Big Grin", "Metal Facemask", "Armor", "Clothing and armour")]
    [InlineData("Capybara Rock", "Rock", "Weapon", "Harvesting tools")]
    [InlineData("Glory Hatchet", null, "Weapon", "Harvesting tools")]
    [InlineData("Neon Garage Door", null, null, "Building and furniture")]
    [InlineData("Neon Longtail", null, "Weapon", "Weapons")]
    [InlineData("Shamrock", null, null, null)]
    [InlineData("", null, null, null)]
    public void RustReadsTheKindThenTheNameThenTheGroup(string itemName, string? itemKind, string? sourceGroup, string? expected) =>
        Assert.Equal(expected, RustItemCategories.GetCategoryName(itemName, itemKind, sourceGroup));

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
    [InlineData("Strange Pocket Purrer", "Cosmetic", "Cosmetics")]
    [InlineData("Vintage Wrangler", "Secondary weapon", "Weapons")]
    [InlineData("Mann Co. Supply Crate Key", null, "Keys and tools")]
    [InlineData("Mann Co. Supply Crate Series #4", null, "Crates and cases")]
    [InlineData("Alien Tech War Paint (Factory New)", null, "War paints")]
    [InlineData("Skull Cracked Shotgun (Factory New)", null, "Weapons")]
    [InlineData("Specialized Killstreak Eyelander Kit Fabricator", null, "Keys and tools")]
    [InlineData("Unusual Taunt: The High Five!", "Taunt 1", "Taunts")]
    [InlineData("Unusual Larrikin Robin", null, "Cosmetics")]
    [InlineData("Punk's Pomp", null, null)]
    public void TeamFortress2ReadsTheKindThenTheName(string itemName, string? itemKind, string? expected) =>
        Assert.Equal(expected, TeamFortress2ItemCategories.GetCategoryName(itemName, itemKind));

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
}
