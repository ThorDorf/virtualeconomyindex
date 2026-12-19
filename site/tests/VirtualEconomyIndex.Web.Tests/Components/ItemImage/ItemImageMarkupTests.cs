using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.ItemImage;

/// <summary>Markup of every ItemImage case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class ItemImageMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "item-image--size-64",
        "item-image--size-128",
        "item-image--size-256",
        "item-image--size-512",
        "item-image--priority",
        "item-image--missing",
        "item-image--placeholder-mode",
        "item-image--decorative-empty-alt",
    ];

    [Fact]
    public async Task Every_case_is_shown_in_the_style_guide_entry()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-image");

        foreach (var caseName in CaseNames)
        {
            Assert.NotNull(document.Case(caseName));
        }
    }

    [Theory]
    [InlineData(64, 48)]
    [InlineData(128, 96)]
    [InlineData(256, 192)]
    [InlineData(512, 384)]
    public async Task Every_img_has_width_and_height_at_four_to_three(int size, int height)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-image");

        var image = document.Case($"item-image--size-{size}").QuerySelector("img.item-image");

        Assert.NotNull(image);
        Assert.Equal($"item-image item-image--{size}", image.GetAttribute("class"));
        Assert.Equal(size.ToString(System.Globalization.CultureInfo.InvariantCulture), image.GetAttribute("width"));
        Assert.Equal(height.ToString(System.Globalization.CultureInfo.InvariantCulture), image.GetAttribute("height"));
        Assert.Equal(ItemImageFixtures.TestImageAddress, image.GetAttribute("src"));
        Assert.Equal(ItemImageFixtures.Alt, image.GetAttribute("alt"));
        Assert.Equal("lazy", image.GetAttribute("loading"));
        Assert.Equal("async", image.GetAttribute("decoding"));
    }

    [Fact]
    public async Task All_images_on_the_page_have_width_and_height()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-image");

        foreach (var image in document.Document.QuerySelectorAll("[data-style-guide-component=\"item-image\"] img"))
        {
            Assert.False(string.IsNullOrEmpty(image.GetAttribute("width")));
            Assert.False(string.IsNullOrEmpty(image.GetAttribute("height")));
        }
    }

    [Fact]
    public async Task The_priority_case_loads_eagerly_with_high_fetch_priority()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-image");

        var image = document.Case("item-image--priority").QuerySelector("img.item-image");

        Assert.NotNull(image);
        Assert.Equal("eager", image.GetAttribute("loading"));
        Assert.Equal("high", image.GetAttribute("fetchpriority"));
    }

    [Theory]
    [InlineData("item-image--missing")]
    [InlineData("item-image--placeholder-mode")]
    public async Task A_missing_image_and_the_placeholder_mode_show_the_box_with_the_icon_and_request_no_image(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-image");

        var stage = document.Case(caseName);
        var box = stage.QuerySelector("span.item-image.item-image--256.item-image--missing");

        Assert.NotNull(box);
        Assert.Equal("img", box.GetAttribute("role"));
        Assert.Equal(ItemImageFixtures.Alt, box.GetAttribute("aria-label"));
        Assert.NotNull(box.QuerySelector("svg use[href$='#image-off']"));
        Assert.Null(stage.QuerySelector("img"));
        Assert.Empty(stage.QuerySelectorAll("[src], [srcset]"));
    }

    [Fact]
    public async Task The_decorative_case_has_an_empty_alt()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-image");

        var image = document.Case("item-image--decorative-empty-alt").QuerySelector("img.item-image");

        Assert.NotNull(image);
        Assert.Equal(string.Empty, image.GetAttribute("alt"));
    }

    [Fact]
    public async Task The_page_requests_no_image_from_an_outside_host()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "item-image");

        foreach (var element in document.Document.QuerySelectorAll("[data-style-guide-component=\"item-image\"] [src], [data-style-guide-component=\"item-image\"] [srcset]"))
        {
            var value = element.GetAttribute("src") ?? element.GetAttribute("srcset") ?? string.Empty;
            Assert.StartsWith("/", value, StringComparison.Ordinal);
        }
    }
}
