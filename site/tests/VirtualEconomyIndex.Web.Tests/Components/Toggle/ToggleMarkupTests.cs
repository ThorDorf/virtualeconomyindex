using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Toggle;

/// <summary>Markup of every Toggle case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class ToggleMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "toggle--off",
        "toggle--on",
        "toggle--disabled-off",
        "toggle--disabled-on",
        "toggle--hover",
        "toggle--focus",
        "toggle--long-label",
    ];

    [Fact]
    public async Task Every_case_is_shown_in_the_style_guide_entry()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "toggle");

        foreach (var caseName in CaseNames)
        {
            Assert.NotNull(document.Case(caseName));
        }
    }

    [Fact]
    public async Task Each_switch_is_a_native_checkbox_with_role_switch_inside_its_label()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "toggle");

        foreach (var caseName in CaseNames)
        {
            var input = document.Case(caseName).QuerySelector("input.toggle__input");

            Assert.NotNull(input);
            Assert.Equal("checkbox", input.GetAttribute("type"));
            Assert.Equal("switch", input.GetAttribute("role"));
            Assert.Equal("true", input.GetAttribute("value"));
            Assert.Equal(ToggleFixtures.Name, input.GetAttribute("name"));
            Assert.Equal("LABEL", input.ParentElement?.TagName);
            Assert.True(input.ParentElement?.ClassList.Contains("toggle"));
        }
    }

    [Fact]
    public async Task The_visible_label_is_the_text_the_case_passed_in()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "toggle");

        var label = document.Case("toggle--off").QuerySelector("label.toggle > span.toggle__label");

        Assert.Equal(ToggleFixtures.Label, label?.TextContent);
    }

    [Fact]
    public async Task The_track_is_hidden_from_assistive_technology_and_holds_the_knob()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "toggle");

        var track = document.Case("toggle--on").QuerySelector("span.toggle__track");

        Assert.Equal("true", track?.GetAttribute("aria-hidden"));
        Assert.NotNull(track?.QuerySelector("span.toggle__knob"));
    }

    [Theory]
    [InlineData("toggle--off", false, false)]
    [InlineData("toggle--on", true, false)]
    [InlineData("toggle--disabled-off", false, true)]
    [InlineData("toggle--disabled-on", true, true)]
    [InlineData("toggle--hover", false, false)]
    [InlineData("toggle--focus", false, false)]
    [InlineData("toggle--long-label", true, false)]
    public async Task The_checked_and_disabled_attributes_match_the_case(string caseName, bool isChecked, bool isDisabled)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "toggle");

        var input = document.Case(caseName).QuerySelector("input.toggle__input");

        Assert.Equal(isChecked, input?.HasAttribute("checked"));
        Assert.Equal(isDisabled, input?.HasAttribute("disabled"));
    }

    [Fact]
    public async Task Each_case_has_its_own_identifier_and_no_script_hook()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "toggle");

        var identifiers = new List<string>();
        foreach (var caseName in CaseNames)
        {
            var input = document.Case(caseName).QuerySelector("input.toggle__input");
            identifiers.Add(input?.Id ?? string.Empty);
            Assert.False(input?.HasAttribute("data-enhance"));
        }

        Assert.Equal(CaseNames.Length, identifiers.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task The_long_label_case_keeps_the_full_label()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "toggle");

        var label = document.Case("toggle--long-label").QuerySelector("span.toggle__label");

        Assert.Equal(ToggleFixtures.LongLabel, label?.TextContent);
    }

    [Fact]
    public async Task The_focus_and_hover_cases_force_their_state_on_the_stage()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "toggle");

        Assert.Equal("focus", document.Case("toggle--focus").GetAttribute("data-force-state"));
        Assert.Equal("hover", document.Case("toggle--hover").GetAttribute("data-force-state"));
    }
}
