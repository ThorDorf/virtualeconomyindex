using VirtualEconomyIndex.Domain.Indexes;

namespace VirtualEconomyIndex.Domain.Tests.Indexes.Entities;

public sealed class MoversWindowKeysTests
{
    private static readonly string[] ExpectedKeys = ["24-hours", "7-days", "30-days"];

    [Fact]
    public void Constants_hold_the_documented_keys()
    {
        Assert.Equal("24-hours", MoversWindowKeys.Hours24);
        Assert.Equal("7-days", MoversWindowKeys.Days7);
        Assert.Equal("30-days", MoversWindowKeys.Days30);
    }

    [Fact]
    public void All_lists_the_three_keys_in_order()
    {
        Assert.Equal(ExpectedKeys, MoversWindowKeys.All);
    }

    [Theory]
    [InlineData("24-hours")]
    [InlineData("7-days")]
    [InlineData("30-days")]
    public void IsValid_accepts_each_documented_key(string windowKey)
    {
        Assert.True(MoversWindowKeys.IsValid(windowKey));
    }

    [Theory]
    [InlineData("")]
    [InlineData("1-hour")]
    [InlineData("24-HOURS")]
    [InlineData("24 hours")]
    [InlineData("14-days")]
    [InlineData(" 7-days")]
    public void IsValid_rejects_every_other_text(string windowKey)
    {
        Assert.False(MoversWindowKeys.IsValid(windowKey));
    }
}
