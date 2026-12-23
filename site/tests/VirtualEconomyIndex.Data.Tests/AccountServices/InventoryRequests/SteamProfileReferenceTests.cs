using VirtualEconomyIndex.Data.AccountServices.InventoryRequests;

namespace VirtualEconomyIndex.Data.Tests.AccountServices.InventoryRequests;

public sealed class SteamProfileReferenceTests
{
    private const string Identifier = "76561190000000001";

    [Theory]
    [InlineData(Identifier)]
    [InlineData("  " + Identifier + " ")]
    [InlineData("https://steamcommunity.com/profiles/" + Identifier)]
    [InlineData("www.steamcommunity.com/profiles/" + Identifier + "/inventory/#730")]
    public void An_identifier_is_read(string text) => Assert.Equal(new SteamProfileReference(Identifier, null), SteamProfileReference.Parse(text));

    [Theory]
    [InlineData("https://steamcommunity.com/id/some-name")]
    [InlineData("steamcommunity.com/id/some-name/inventory/")]
    [InlineData("HTTP://WWW.STEAMCOMMUNITY.COM/ID/some-name?l=danish")]
    public void A_name_in_an_address_is_read(string text) => Assert.Equal(new SteamProfileReference(null, "some-name"), SteamProfileReference.Parse(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("some-name")]
    [InlineData("12345678901234567")]
    [InlineData("https://steamcommunity.com.example.org/id/some-name")]
    [InlineData("https://example.org/?x=steamcommunity.com/id/some-name")]
    [InlineData("https://steamcommunity.com/id/some name")]
    [InlineData("https://steamcommunity.com/market/")]
    public void Anything_else_is_refused(string? text) => Assert.Null(SteamProfileReference.Parse(text));
}
