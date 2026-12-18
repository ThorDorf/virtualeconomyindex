using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Button;

public sealed class ButtonMarkupTests
{
    [Theory]
    [InlineData("button--primary-small", "button button--primary button--small")]
    [InlineData("button--primary-medium", "button button--primary button--medium")]
    [InlineData("button--primary-large", "button button--primary button--large")]
    [InlineData("button--secondary-small", "button button--secondary button--small")]
    [InlineData("button--secondary-medium", "button button--secondary button--medium")]
    [InlineData("button--secondary-large", "button button--secondary button--large")]
    [InlineData("button--tertiary-small", "button button--tertiary button--small")]
    [InlineData("button--tertiary-medium", "button button--tertiary button--medium")]
    [InlineData("button--tertiary-large", "button button--tertiary button--large")]
    [InlineData("button--destructive-small", "button button--destructive button--small")]
    [InlineData("button--destructive-medium", "button button--destructive button--medium")]
    [InlineData("button--destructive-large", "button button--destructive button--large")]
    [InlineData("button--default", "button button--secondary button--medium")]
    public async Task Each_variant_and_size_renders_the_named_classes_without_button_attributes(string caseName, string expectedClass)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "button");

        var button = document.Case(caseName).QuerySelector("button");

        Assert.NotNull(button);
        Assert.Equal(expectedClass, button.GetAttribute("class"));
        Assert.False(button.HasAttribute("button-variant"));
        Assert.False(button.HasAttribute("button-size"));
    }

    [Fact]
    public async Task The_icon_is_the_first_child_at_sixteen_pixels()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "button");

        var icon = document.Case("button--with-icon").QuerySelector("button > svg.icon");

        Assert.NotNull(icon);
        Assert.Equal("16", icon.GetAttribute("width"));
        Assert.Equal("#download", icon.QuerySelector("use")?.GetAttribute("href")?.Substring("/images/icons.svg".Length));
    }

    [Fact]
    public async Task The_loading_button_is_busy_disabled_and_shows_the_loader()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "button");

        var button = document.Case("button--loading").QuerySelector("button");

        Assert.NotNull(button);
        Assert.Equal("true", button.GetAttribute("aria-busy"));
        Assert.True(button.HasAttribute("disabled"));
        Assert.Equal("/images/icons.svg#loader", button.QuerySelector("svg use")?.GetAttribute("href"));
    }

    [Fact]
    public async Task The_icon_only_button_has_the_class_and_an_accessible_name()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "button");

        var button = document.Case("button--icon-only").QuerySelector("button");

        Assert.NotNull(button);
        Assert.Contains("button--icon-only", button.ClassList);
        Assert.False(string.IsNullOrWhiteSpace(button.GetAttribute("aria-label")));
    }

    [Fact]
    public async Task The_link_cases_render_anchors_and_the_disabled_link_is_aria_disabled()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "button");

        var link = document.Case("button--link").QuerySelector("a");
        var disabledLink = document.Case("button--link-disabled").QuerySelector("a");

        Assert.NotNull(link);
        Assert.Contains("button", link.ClassList);
        Assert.NotNull(disabledLink);
        Assert.Equal("true", disabledLink.GetAttribute("aria-disabled"));
    }

    [Fact]
    public async Task The_disabled_case_has_disabled_buttons()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "button");

        var buttons = document.Case("button--disabled").QuerySelectorAll("button");

        Assert.Equal(2, buttons.Length);
        Assert.All(buttons, button => Assert.True(button.HasAttribute("disabled")));
    }

    [Theory]
    [InlineData("button--hover")]
    [InlineData("button--focus")]
    public async Task The_forced_state_cases_mark_their_stage(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "button");

        var stage = document.Case(caseName);

        Assert.Equal(caseName == "button--hover" ? "hover" : "focus", stage.GetAttribute("data-force-state"));
        Assert.Equal(3, stage.QuerySelectorAll("button").Length);
    }

    [Fact]
    public async Task The_style_guide_lists_twenty_two_cases()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "button");

        var names = document.Document.QuerySelectorAll("section[data-style-guide-case]")
            .Select(section => section.GetAttribute("data-style-guide-case"))
            .ToList();

        Assert.Equal(22, names.Count);
        Assert.All(names, name => Assert.StartsWith("button--", name, StringComparison.Ordinal));
    }
}
