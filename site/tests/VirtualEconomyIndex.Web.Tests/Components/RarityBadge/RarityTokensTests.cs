using VirtualEconomyIndex.Web.Components.RarityBadge;

namespace VirtualEconomyIndex.Web.Tests.Components.RarityBadge;

public sealed class RarityTokensTests
{
    [Theory]
    [InlineData(RarityGrade.Consumer, "--color-rarity-consumer")]
    [InlineData(RarityGrade.Industrial, "--color-rarity-industrial")]
    [InlineData(RarityGrade.MilSpec, "--color-rarity-mil-spec")]
    [InlineData(RarityGrade.Restricted, "--color-rarity-restricted")]
    [InlineData(RarityGrade.Classified, "--color-rarity-classified")]
    [InlineData(RarityGrade.Covert, "--color-rarity-covert")]
    [InlineData(RarityGrade.Extraordinary, "--color-rarity-extraordinary")]
    public void Each_grade_maps_to_its_token_of_section_2_2(RarityGrade grade, string token)
    {
        Assert.Equal(token, RarityTokens.GetColourToken(grade));
    }

    [Theory]
    [InlineData(ItemQuality.StatTrak, "--color-quality-stattrak")]
    [InlineData(ItemQuality.Souvenir, "--color-quality-souvenir")]
    public void Each_quality_maps_to_its_token_of_section_2_2(ItemQuality quality, string token)
    {
        Assert.Equal(token, RarityTokens.GetColourToken(quality));
    }

    [Fact]
    public void A_normal_item_has_no_quality_colour()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => RarityTokens.GetColourToken(ItemQuality.None));
    }
}
