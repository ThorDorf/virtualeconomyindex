using System.Globalization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Extensions.FileProviders;
using VirtualEconomyIndex.Web.Components.ShareCard;
using VirtualEconomyIndex.Web.Tests.Layout;
using VirtualEconomyIndex.Web.Tests.Styles;

namespace VirtualEconomyIndex.Web.Tests.Components.ShareCard;

public sealed partial class ShareCardSvgRendererTests
{
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    private static readonly ShareCardModel Redline = new(
        "AK-47 | Redline", "$31.65", "−4.1%", -4.1m, "in 30 days", [33m, 32m, 31.65m], "22 Dec 2026", "Typical price, Field-Tested", 0);

    [Fact]
    public void The_card_says_what_the_item_is_what_it_costs_and_how_it_moved()
    {
        var card = Render(Redline);

        Assert.Equal(
            ["22 Dec 2026", "AK-47 | Redline", "$31.65", "−4.1% in 30 days", "virtualeconomyindex.com", "Typical price, Field-Tested"],
            card.Descendants(Svg + "text").Select(text => text.Value));
        Assert.Contains(card.Descendants(Svg + "path"), path => path.Attribute("fill")?.Value == ShareCardPalette.Loss);
        Assert.Contains(card.Descendants(Svg + "polyline"), line => line.Attribute("stroke")?.Value == ShareCardPalette.Ink);
    }

    [Fact]
    public void The_answers_of_a_round_stand_in_a_row_inside_the_card()
    {
        var card = Render(Redline with { Closes = [], ChangeText = null, Marks = [true, false, true, true, true, true, true, true, true, true] });

        var marks = card.Descendants(Svg + "circle").Select(circle => circle.Attribute("fill")!.Value).ToList();
        Assert.Equal(10, marks.Count);
        Assert.Equal([ShareCardPalette.Gain, ShareCardPalette.Loss], marks.Take(2));
        // Ten marks of 89 and nine gaps of 20 fill the 1,072 between the margins.
        Assert.Contains("translate(1045 400)", card.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void The_card_refers_to_nothing_outside_itself()
    {
        var card = Render(Redline);

        Assert.Empty(card.Descendants(Svg + "image"));
        Assert.DoesNotContain(card.Descendants().Attributes(), attribute => attribute.Name.LocalName == "href" || attribute.Value.Contains("url(", StringComparison.Ordinal));
    }

    [Fact]
    public void Without_a_history_the_card_has_no_line_and_no_change()
    {
        var card = Render(Redline with { Closes = [31.65m], ChangeText = null, ChangePercent = null });

        Assert.Empty(card.Descendants(Svg + "polygon"));
        Assert.DoesNotContain("in 30 days", card.Value, StringComparison.Ordinal);
    }

    [Fact]
    public void A_change_of_zero_has_no_arrow()
    {
        var card = Render(Redline with { ChangeText = "0.0%", ChangePercent = 0.01m });

        Assert.DoesNotContain(card.Descendants(Svg + "path"), path => path.Attribute("fill")?.Value is ShareCardPalette.Gain or ShareCardPalette.Loss);
    }

    [Fact]
    public void Special_characters_of_a_name_are_escaped() =>
        Assert.Contains("Sticker | <A> & \"B\"", Render(Redline with { Title = "Sticker | <A> & \"B\"" }).Value, StringComparison.Ordinal);

    [Theory]
    [InlineData("★ Karambit | Doppler", "Karambit | Doppler")]
    [InlineData("M4A4 | 龍王 (Dragon King)", "M4A4 | (Dragon King)")]
    [InlineData("Sticker | Natus Vincere (Holo) | Stockholm 2021", "Sticker | Natus Vincere (Holo) |", "Stockholm 2021")]
    [InlineData("Souvenir Package of the Grand Final between the Two Best Teams of the Whole World", "Souvenir Package of the Grand Final", "between the Two Best Teams of the W…")]
    public void A_long_name_takes_two_lines(string title, params string[] lines) =>
        Assert.Equal(lines, ShareCardSvgRenderer.BreakTitle(title));

    [Fact]
    public void The_backgrounds_are_those_of_the_item_stage()
    {
        var css = File.ReadAllText(Path.Combine(RepositoryPaths.StylesDirectory(), "tokens", "item-tint.css"));
        var block = css[css.IndexOf("[data-item-tint] {", StringComparison.Ordinal)..];
        var values = NumberPattern().Matches(block[..block.IndexOf('}', StringComparison.Ordinal)])
            .ToDictionary(match => match.Groups[1].Value, match => double.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));

        Assert.Equal(ShareCardPalette.StageLightness, values["tint-stage-lightness"]);
        Assert.Equal(ShareCardPalette.StageChroma, values["tint-stage-chroma"]);
        Assert.Equal(ShareCardPalette.GroundLightness, values["tint-ground-lightness"]);
        Assert.Equal(ShareCardPalette.GroundChroma, values["tint-ground-chroma"]);
        Assert.Equal("#252525", ShareCardPalette.Stage(null));
        Assert.Equal(12, Enumerable.Range(0, 12).Select(step => ShareCardPalette.Stage(step)).Distinct().Count());
    }

    private static XElement Render(ShareCardModel model)
    {
        using var webRoot = new PhysicalFileProvider(Path.Combine(RepositoryPaths.SiteDirectory(), "src", "VirtualEconomyIndex.Web", "wwwroot"));
        using var environment = new TestWebHostEnvironment { WebRootFileProvider = webRoot };
        return XDocument.Parse(new ShareCardSvgRenderer(environment).Render(model)).Root!;
    }

    [GeneratedRegex(@"--([a-z-]+):\s*([0-9.]+);")]
    private static partial Regex NumberPattern();
}
