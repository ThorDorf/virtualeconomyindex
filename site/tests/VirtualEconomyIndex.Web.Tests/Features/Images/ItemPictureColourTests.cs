using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Tests.Features.Images;

/// <summary>Reads the real embedded file that <c>infrastructure/item_picture_colours.py</c> wrote.</summary>
public sealed class ItemPictureColourTests
{
    /// <summary>Desert Eagle | Blaze: orange flames, hue 48 degrees.</summary>
    private const string OrangePictureKey = "i0CoZ81Ui0m-9KwlBY1L_18myuGuq1wfhWSaZgMttyVfPaERSR0Wqmu7LAocGIGz3UqlXOLrxM-vMGmW8VNxu5Dx60noTyL1m5fn8Sdk7vORbqhsLfWAMWuZxuZi_uI_TX6wxxkjsGXXnImsJ37COlUoWcByEOMOtxa5kdXmNu3htVPZjN1bjXKpkHLRfQU";

    /// <summary>MP7 | Whiteout: a white weapon.</summary>
    private const string WhitePictureKey = "i0CoZ81Ui0m-9KwlBY1L_18myuGuq1wfhWSaZgMttyVfPaERSR0Wqmu7LAocGIGz3UqlXOLrxM-vMGmW8VNxu5Dx60noTyL8jsHf7i1k-PqnfKFiNeSsAm6Xyfo4teU9Hirmx0gh4GXdy9atInqfOAcgCscmRrNetxewl9HjP7_jsgfei5UFk3u-0OOK7w";

    private readonly ItemPictureColour colour = new(Options.Create(new ItemPageOptions { GameTints = { ["mtg"] = 9 } }));

    [Theory]
    [InlineData("https://community.akamai.steamstatic.com/economy/image/")]
    [InlineData("https://community.cloudflare.steamstatic.com/economy/image/")]
    [InlineData("")]
    public void A_measured_picture_has_the_step_of_its_colour_on_every_host(string addressStart)
    {
        Assert.Equal(2, colour.GetHueStep(addressStart + OrangePictureKey));
        Assert.Null(colour.GetHueStep(addressStart + WhitePictureKey));
    }

    [Fact]
    public void Only_an_item_without_a_picture_takes_the_colour_of_its_game()
    {
        Assert.Equal(9, colour.GetHueStep(null, "mtg"));
        Assert.Equal(9, colour.GetHueStep(string.Empty, "mtg"));
        Assert.Null(colour.GetHueStep(null, "cs2"));
        Assert.Equal(2, colour.GetHueStep(OrangePictureKey, "mtg"));
        Assert.Null(colour.GetHueStep(WhitePictureKey, "mtg"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("https://community.akamai.steamstatic.com/economy/image/a-picture-that-was-never-measured")]
    [InlineData("https://cdn.steamstatic.com/apps/730/icons/econ/tools/key.png")]
    public void An_unknown_picture_is_neutral(string? address)
    {
        Assert.Null(colour.GetHueStep(address));
    }
}
