using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Owner.Status;

namespace VirtualEconomyIndex.Web.Tests.Pages.Owner.Status;

public sealed class OwnerKeyCookieTests
{
    private const string Key = "owner-cookie-test-key-0123456789";

    private static OwnerKeyCookie Create(string? key) => new(Options.Create(OwnerStatusTestOptions.Create(key)));

    [Fact]
    public void The_cookie_value_is_not_the_key_and_does_not_contain_it()
    {
        var value = OwnerKeyCookie.CreateValue(Key);

        Assert.NotEqual(Key, value);
        Assert.DoesNotContain(Key, value, StringComparison.Ordinal);
    }

    [Fact]
    public void The_cookie_value_is_stable_for_one_key_and_differs_between_keys()
    {
        Assert.Equal(OwnerKeyCookie.CreateValue(Key), OwnerKeyCookie.CreateValue(Key));
        Assert.NotEqual(OwnerKeyCookie.CreateValue(Key), OwnerKeyCookie.CreateValue(Key + "x"));
    }

    [Fact]
    public void The_cookie_of_the_configured_key_is_valid()
    {
        Assert.True(Create(Key).IsValid(OwnerKeyCookie.CreateValue(Key)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("forged")]
    [InlineData(Key)]
    public void A_forged_cookie_is_refused(string? value)
    {
        Assert.False(Create(Key).IsValid(value));
    }

    [Fact]
    public void A_cookie_made_with_another_key_is_refused()
    {
        Assert.False(Create(Key).IsValid(OwnerKeyCookie.CreateValue("another-key")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void With_no_configured_key_nothing_is_valid(string? configuredKey)
    {
        var cookie = Create(configuredKey);

        Assert.False(cookie.IsValid(OwnerKeyCookie.CreateValue(Key)));
        Assert.False(cookie.IsKeyAccepted(Key));
        Assert.False(cookie.IsKeyAccepted(string.Empty));
    }

    [Fact]
    public void Only_the_configured_key_is_accepted()
    {
        var cookie = Create(Key);

        Assert.True(cookie.IsKeyAccepted(Key));
        Assert.False(cookie.IsKeyAccepted(Key + "x"));
        Assert.False(cookie.IsKeyAccepted(null));
    }
}
