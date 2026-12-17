using VirtualEconomyIndex.Domain.Pricing;

namespace VirtualEconomyIndex.Domain.Tests.Pricing;

public sealed class CurrencyCodeTests
{
    [Fact]
    public void Well_known_codes_have_their_values()
    {
        Assert.Equal("USD", CurrencyCode.UnitedStatesDollar.Value);
        Assert.Equal("EUR", CurrencyCode.Euro.Value);
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("RS3GOLD")]
    [InlineData("ABCDEFGHIJ")]
    public void Valid_values_are_accepted(string value) => Assert.Equal(value, new CurrencyCode(value).Value);

    [Theory]
    [InlineData("")]
    [InlineData("US")]
    [InlineData("usd")]
    [InlineData("US D")]
    [InlineData("ABCDEFGHIJK")]
    public void Invalid_values_throw(string value) => Assert.Throws<ArgumentException>(() => new CurrencyCode(value));

    [Fact]
    public void Null_throws() => Assert.Throws<ArgumentNullException>(() => new CurrencyCode(null!));
}
