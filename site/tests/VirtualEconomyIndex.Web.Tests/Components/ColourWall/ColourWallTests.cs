using System.Globalization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ColourWall;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.ColourWall;

public sealed class ColourWallTests
{
    [Fact]
    public void The_text_is_readable_on_every_colour()
    {
        for (var red = 0; red < 256; red += 15)
        {
            for (var green = 0; green < 256; green += 15)
            {
                for (var blue = 0; blue < 256; blue += 15)
                {
                    var colour = new ItemColour(string.Create(CultureInfo.InvariantCulture, $"#{red:x2}{green:x2}{blue:x2}"));
                    var contrast = colour.Ink == "light" ? 1.05 / (colour.Luminance + 0.05) : (colour.Luminance + 0.05) / 0.05;
                    Assert.True(contrast >= 4.5, $"{colour.Hex}: {contrast:0.00}");
                }
            }
        }
    }

    [Fact]
    public void An_item_without_a_colour_has_none()
    {
        Assert.Null(ItemColour.From(null));
        Assert.Null(ItemColour.From(new ItemColourAttributes()));
        Assert.Equal(new ItemColour("#5052d9", true), ItemColour.From(new ItemColourAttributes("#5052d9", true)));
    }

    [Fact]
    public async Task The_swatches_go_around_the_colour_circle_and_end_with_white_and_black()
    {
        using var factory = new StyleGuideApplicationFactory();
        var wall = (await StyleGuideDocument.LoadAsync(factory, "colour-wall")).Case("colour-wall--dyes");

        Assert.Equal(["Metallic Red", "Pastel Green", "Metallic Blue", "Pure White", "Jet Black"], wall.QuerySelectorAll(".colour-wall__name").Select(name => name.TextContent));
        Assert.Equal(["light", "dark", "light", "dark", "light"], wall.QuerySelectorAll(".colour-wall__tile").Select(tile => tile.GetAttribute("data-colour-ink")));
        Assert.Equal("#b61d4b", wall.QuerySelector("rect")!.GetAttribute("fill"));
        Assert.Equal(2, wall.QuerySelectorAll("[data-metallic='true']").Length);
        Assert.Empty(wall.QuerySelectorAll("[style]"));
        Assert.True(wall.QuerySelector("[role='group']")!.HasAttribute("hidden"));
    }
}
