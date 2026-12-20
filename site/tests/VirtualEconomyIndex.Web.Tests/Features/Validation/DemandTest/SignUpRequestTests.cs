using VirtualEconomyIndex.Web.Features.Validation.DemandTest;

namespace VirtualEconomyIndex.Web.Tests.Features.Validation.DemandTest;

public sealed class SignUpRequestTests
{
    [Theory]
    [InlineData(" Name@Example.com ", "name@example.com")]
    [InlineData("first.last+tag@example.co.uk", "first.last+tag@example.co.uk")]
    public void A_valid_address_is_trimmed_and_lower_case(string value, string expected)
    {
        Assert.Equal(expected, SignUpRequest.NormalizeEmail(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("name")]
    [InlineData("name@localhost")]
    [InlineData("Name <name@example.com>")]
    [InlineData("two words@example.com")]
    public void Anything_else_is_refused(string? value)
    {
        Assert.Null(SignUpRequest.NormalizeEmail(value));
    }

    [Fact]
    public void An_address_over_256_characters_is_refused()
    {
        Assert.Null(SignUpRequest.NormalizeEmail(new string('a', 250) + "@example.com"));
    }
}
