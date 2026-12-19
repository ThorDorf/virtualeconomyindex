using VirtualEconomyIndex.Web.Components.StyleGuide;
using VirtualEconomyIndex.Web.Tests.Styles;

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

public sealed class TokenCatalogueTests
{
    private const string DarkCss = """
        @theme static {
          --color-*: initial;
          --spacing: 0.25rem;
          --color-canvas: #0d1117;
          --color-surface: #161b22;
          --color-raised: #1c2330;
          --color-overlay: #262e3b;
          --color-ink: #e6edf3;
          --color-ink-secondary: #b1bac4;
          --color-neutral: var(--color-ink-secondary);
          --color-gain: #16c784;
          --color-gain-tint: #10261f;
          --color-series-1: #338ced;
          --text-body: 1rem;
          --text-body--line-height: 1.5rem;
          --text-body--font-weight: 400;
          --radius-medium: 0.5rem;
          --border-width: 1px;
          --shadow-raised: 0 1px 2px rgb(0 0 0 / 0.4);
        }
        """;

    private const string LightCss = """
        [data-theme="light"] {
          --color-canvas: #f5f7fa;
          --color-surface: #ffffff;
          --color-raised: #eef1f5;
          --color-overlay: #e4e8ee;
          --color-ink: #10161d;
          --color-gain: #08703f;
          --shadow-raised: 0 1px 2px rgb(16 22 29 / 0.08);
        }
        """;

    private const string ChangePaletteCss = """
        [data-change-palette="blue-orange"] { --color-gain: #56b4e9; }
        [data-change-palette="blue-orange"][data-theme="light"] { --color-gain: #005f99; }
        """;

    private const string RarityCss = ":root { --color-rarity-covert: #eb4b4b; }";

    [Fact]
    public void Colours_have_their_group_their_value_in_each_theme_and_the_contrast_against_the_four_layers()
    {
        var catalogue = TokenCatalogue.FromCss(DarkCss, LightCss, ChangePaletteCss, RarityCss);

        var ink = catalogue.Colours.Single(token => token.Name == "--color-ink");

        Assert.Equal(ColourTokenGroup.Foreground, ink.Group);
        Assert.Equal("#e6edf3", ink.Dark.Value);
        Assert.Equal("#10161d", ink.Light.Value);
        Assert.Equal(["16.02", "14.64", "13.34", "11.57"], ink.Dark.Contrast.Select(ratio => ratio!.Value.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).ToArray());
        Assert.Null(ink.ChangePaletteDark);
    }

    [Fact]
    public void A_token_that_the_light_theme_does_not_declare_keeps_its_dark_value()
    {
        var catalogue = TokenCatalogue.FromCss(DarkCss, LightCss, ChangePaletteCss, RarityCss);

        var secondary = catalogue.Colours.Single(token => token.Name == "--color-ink-secondary");

        Assert.Equal(secondary.Dark.Value, secondary.Light.Value);
    }

    [Fact]
    public void A_reference_to_another_token_is_resolved()
    {
        var catalogue = TokenCatalogue.FromCss(DarkCss, LightCss, ChangePaletteCss, RarityCss);

        Assert.Equal("#b1bac4", catalogue.Colours.Single(token => token.Name == "--color-neutral").Dark.Value);
    }

    [Fact]
    public void The_change_palette_values_are_kept_for_the_tokens_it_reassigns()
    {
        var catalogue = TokenCatalogue.FromCss(DarkCss, LightCss, ChangePaletteCss, RarityCss);

        var gain = catalogue.Colours.Single(token => token.Name == "--color-gain");

        Assert.Equal("#56b4e9", gain.ChangePaletteDark!.Value);
        Assert.Equal("#005f99", gain.ChangePaletteLight!.Value);
        Assert.Equal("#16c784", gain.Dark.Value);
    }

    [Fact]
    public void Groups_follow_the_token_names()
    {
        var catalogue = TokenCatalogue.FromCss(DarkCss, LightCss, ChangePaletteCss, RarityCss);

        Assert.Equal(["--color-canvas", "--color-surface", "--color-raised", "--color-overlay"], catalogue.ColoursIn(ColourTokenGroup.BackgroundLayer).Select(token => token.Name).ToArray());
        Assert.Equal(["--color-gain-tint"], catalogue.ColoursIn(ColourTokenGroup.Tint).Select(token => token.Name).ToArray());
        Assert.Equal(["--color-series-1"], catalogue.ColoursIn(ColourTokenGroup.Series).Select(token => token.Name).ToArray());
        Assert.Equal(["--color-rarity-covert"], catalogue.ColoursIn(ColourTokenGroup.Rarity).Select(token => token.Name).ToArray());
    }

    [Fact]
    public void Type_scale_radius_and_shadow_are_read_with_both_theme_values()
    {
        var catalogue = TokenCatalogue.FromCss(DarkCss, LightCss, ChangePaletteCss, RarityCss);

        Assert.Equal("0.25rem", catalogue.SpacingUnit);
        Assert.Equal(new TypeScaleStep("body", "1rem", "1.5rem", "400"), Assert.Single(catalogue.TypeScale));
        Assert.Equal(["--radius-medium", "--border-width"], catalogue.Radii.Select(token => token.Name).ToArray());
        var shadow = Assert.Single(catalogue.Shadows);
        Assert.Equal("0 1px 2px rgb(0 0 0 / 0.4)", shadow.Dark);
        Assert.Equal("0 1px 2px rgb(16 22 29 / 0.08)", shadow.Light);
    }

    [Fact]
    public void A_folder_without_token_files_gives_an_empty_catalogue()
    {
        var catalogue = TokenCatalogue.Load(Path.Combine(Path.GetTempPath(), "virtualeconomyindex-no-tokens-" + Guid.NewGuid().ToString("N")));

        Assert.False(catalogue.IsAvailable);
        Assert.Empty(catalogue.Colours);
    }

    [Fact]
    public void The_real_token_files_give_the_contrast_figures_of_the_design_document()
    {
        var webProject = Path.GetFullPath(Path.Combine(RepositoryPaths.StylesDirectory(), ".."));

        var catalogue = TokenCatalogue.Load(webProject);

        Assert.True(catalogue.IsAvailable);
        var accent = catalogue.Colours.Single(token => token.Name == "--color-accent");
        Assert.Equal(["7.49", "6.85", "6.24", "5.41"], accent.Dark.Contrast.Select(ratio => Math.Round(ratio!.Value, 2).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).ToArray());
        Assert.Equal(["5.95", "6.39", "5.64", "5.19"], accent.Light.Contrast.Select(ratio => Math.Round(ratio!.Value, 2).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)).ToArray());
        Assert.Equal(6, catalogue.ColoursIn(ColourTokenGroup.Series).Count());
        Assert.Equal(9, catalogue.ColoursIn(ColourTokenGroup.Rarity).Count());
        Assert.Equal(4, catalogue.Colours.Count(token => token.ChangePaletteDark is not null));
        Assert.Equal(10, catalogue.TypeScale.Count);
    }
}
