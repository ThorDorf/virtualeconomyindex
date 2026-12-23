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

    /// <summary>A courier of Dota 2 before its grey background.</summary>
    private const string FramedPictureKey = "i0CoZ81Ui0m-9KwlBY1L_18myuGuq1wfhWSaZgMttydbPaERSR0Wqmu7LAocGIa5zlm5VeSbwcujLESF6kV9u4X16ED1Tg75n5ixwi5a_fWrJqU4IqTACGPHkb9wtbI6Fy3qlx916jvUztqqcyrEZgEoA5NzQO5cukam0oqwwuzFpS4";

    private readonly ItemPictureColour colour = new(Options.Create(new ItemPageOptions { GameTints = { ["mtg"] = 9 } }));

    [Theory]
    [InlineData("https://community.akamai.steamstatic.com/economy/image/")]
    [InlineData("https://community.cloudflare.steamstatic.com/economy/image/")]
    [InlineData("")]
    public void A_measured_picture_has_the_step_of_its_colour_on_every_host(string addressStart)
    {
        Assert.Equal(2, colour.GetHueStep(addressStart + OrangePictureKey));
        Assert.True(colour.HasClearColour(addressStart + OrangePictureKey));
    }

    [Fact]
    public void A_picture_without_a_clear_colour_has_the_same_step_on_every_host()
    {
        var step = colour.GetHueStep(WhitePictureKey);

        Assert.False(colour.HasClearColour(WhitePictureKey));
        Assert.NotNull(step);
        Assert.Equal(step, colour.GetHueStep("https://community.akamai.steamstatic.com/economy/image/" + WhitePictureKey));
        Assert.Equal(step, colour.GetHueStep("https://community.cloudflare.steamstatic.com/economy/image/" + WhitePictureKey));
    }

    [Theory]
    [InlineData("object:potion-red", 1, true)]
    [InlineData("object:coins-gold", 3, true)]
    [InlineData("object:bone-neutral", null, false)]
    public void A_drawing_has_the_colour_of_its_name(string key, int? step, bool isClear)
    {
        Assert.Equal(step, colour.GetHueStep(key));
        Assert.Equal(isClear, colour.HasClearColour(key));
    }

    [Fact]
    public void Only_a_photograph_with_its_own_background_is_framed()
    {
        Assert.True(colour.IsFramed("https://community.akamai.steamstatic.com/economy/image/" + FramedPictureKey));
        Assert.False(colour.IsFramed(OrangePictureKey));
        Assert.False(colour.IsFramed(WhitePictureKey));
        Assert.False(colour.IsFramed(null));
    }

    [Fact]
    public void Unmeasured_pictures_have_steps_across_the_colour_circle()
    {
        var pictureSteps = Enumerable.Range(0, 200)
            .Select(number => colour.GetHueStep($"https://cdn.steamstatic.com/apps/730/icons/econ/tools/{number}.png"))
            .ToList();

        Assert.All(pictureSteps, step => Assert.InRange(step!.Value, 0, 11));
        Assert.Equal(12, pictureSteps.Distinct().Count());
    }

    [Fact]
    public void Our_own_drawing_has_the_configured_colour_or_none()
    {
        var drawn = new ItemPictureColour(Options.Create(new ItemPageOptions { GameTints = { ["rs3"] = 7 }, PictureTints = { ["/images/drawn/party-hat-blue.webp"] = 9 } }));

        Assert.Equal(9, drawn.GetHueStep("/images/drawn/party-hat-blue.webp", "rs3"));
        Assert.Null(drawn.GetHueStep("/images/drawn/party-hat-white.webp", "rs3"));
    }

    [Fact]
    public void Only_an_item_without_a_picture_takes_the_colour_of_its_game()
    {
        Assert.Equal(9, colour.GetHueStep(null, "mtg"));
        Assert.Equal(9, colour.GetHueStep(string.Empty, "mtg"));
        Assert.Null(colour.GetHueStep(null, "cs2"));
        Assert.Equal(2, colour.GetHueStep(OrangePictureKey, "mtg"));
        Assert.Equal(colour.GetHueStep(WhitePictureKey), colour.GetHueStep(WhitePictureKey, "mtg"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void No_picture_has_no_step(string? address)
    {
        Assert.Null(colour.GetHueStep(address));
        Assert.False(colour.HasClearColour(address));
    }
}
