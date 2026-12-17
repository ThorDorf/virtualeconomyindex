using VirtualEconomyIndex.Domain.Slugs;

namespace VirtualEconomyIndex.Domain.Tests.Slugs;

public sealed class SlugTests
{
    [Theory]
    [InlineData("ak-47-redline")]
    [InlineData("standard")]
    [InlineData("2016")]
    public void A_valid_value_is_accepted(string value)
    {
        Assert.Equal(value, new Slug(value).ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("AK-47")]
    [InlineData("-ak")]
    [InlineData("ak-")]
    [InlineData("ak--47")]
    [InlineData("ak 47")]
    [InlineData("ak_47")]
    public void An_invalid_value_throws(string value)
    {
        Assert.Throws<ArgumentException>(() => new Slug(value));
    }

    [Fact]
    public void A_value_of_81_characters_throws()
    {
        var value = new string('a', 81);

        Assert.Throws<ArgumentException>(() => new Slug(value));
    }

    [Fact]
    public void A_value_of_80_characters_is_accepted()
    {
        var value = new string('a', 80);

        Assert.Equal(value, new Slug(value).Value);
    }
}
