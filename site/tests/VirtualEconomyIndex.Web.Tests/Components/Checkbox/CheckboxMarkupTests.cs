using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.Checkbox;

/// <summary>Markup of every Checkbox case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class CheckboxMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "checkbox--unchecked",
        "checkbox--checked",
        "checkbox--disabled",
        "checkbox--disabled-checked",
        "checkbox--error",
        "checkbox--focus",
        "checkbox--hover",
        "checkbox--long-label",
    ];

    [Fact]
    public async Task Every_case_is_shown_in_the_style_guide_entry()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "checkbox");

        foreach (var caseName in CaseNames.Append("checkbox--group-of-four"))
        {
            Assert.NotNull(document.Case(caseName));
        }
    }

    [Fact]
    public async Task Each_box_is_a_native_checkbox_inside_its_label_and_the_label_holds_the_text()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "checkbox");

        foreach (var caseName in CaseNames)
        {
            var input = document.Case(caseName).QuerySelector("label.checkbox > input.checkbox__input");

            Assert.NotNull(input);
            Assert.Equal("checkbox", input.GetAttribute("type"));
            Assert.Equal("true", input.GetAttribute("value"));
            Assert.Equal(CheckboxFixtures.Name, input.GetAttribute("name"));
            Assert.False(input.HasAttribute("role"));
        }

        var label = document.Case("checkbox--unchecked").QuerySelector("label.checkbox > span.checkbox__label");
        Assert.Equal(CheckboxFixtures.Label, label?.TextContent);
    }

    [Theory]
    [InlineData("checkbox--unchecked", false, false)]
    [InlineData("checkbox--checked", true, false)]
    [InlineData("checkbox--disabled", false, true)]
    [InlineData("checkbox--disabled-checked", true, true)]
    [InlineData("checkbox--error", false, false)]
    [InlineData("checkbox--focus", false, false)]
    [InlineData("checkbox--hover", false, false)]
    [InlineData("checkbox--long-label", true, false)]
    public async Task The_checked_and_disabled_attributes_match_the_case(string caseName, bool isChecked, bool isDisabled)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "checkbox");

        var input = document.Case(caseName).QuerySelector("input.checkbox__input");

        Assert.Equal(isChecked, input?.HasAttribute("checked"));
        Assert.Equal(isDisabled, input?.HasAttribute("disabled"));
    }

    [Fact]
    public async Task The_error_text_is_a_paragraph_tied_to_the_input_by_describedby()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "checkbox");

        var errorCase = document.Case("checkbox--error");
        var input = errorCase.QuerySelector("input.checkbox__input");
        var error = errorCase.QuerySelector("p.checkbox__error");

        Assert.NotNull(error);
        Assert.Equal(CheckboxFixtures.ErrorMessage, error.TextContent.Trim());
        Assert.Equal("true", input?.GetAttribute("aria-invalid"));
        Assert.Equal(error.Id, input?.GetAttribute("aria-describedby"));
        Assert.NotNull(errorCase.QuerySelector("p.checkbox__error > svg.icon"));
    }

    [Fact]
    public async Task Cases_without_an_error_have_no_error_text_and_no_describedby()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "checkbox");

        foreach (var caseName in CaseNames.Where(name => name != "checkbox--error"))
        {
            Assert.Null(document.Case(caseName).QuerySelector("p.checkbox__error"));
            Assert.False(document.Case(caseName).QuerySelector("input.checkbox__input")?.HasAttribute("aria-describedby"));
            Assert.False(document.Case(caseName).QuerySelector("input.checkbox__input")?.HasAttribute("aria-invalid"));
        }
    }

    [Fact]
    public async Task Each_case_has_its_own_identifier_and_no_script_hook()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "checkbox");

        var identifiers = new List<string>();
        foreach (var caseName in CaseNames)
        {
            var input = document.Case(caseName).QuerySelector("input.checkbox__input");
            identifiers.Add(input?.Id ?? string.Empty);
            Assert.False(input?.HasAttribute("data-enhance"));
        }

        Assert.Equal(CaseNames.Length, identifiers.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task The_group_case_is_a_fieldset_with_a_legend_and_four_checkboxes_of_which_the_first_is_checked()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "checkbox");

        var group = document.Case("checkbox--group-of-four");
        var inputs = group.QuerySelectorAll("fieldset > label.checkbox > input.checkbox__input").ToList();

        Assert.Equal(CheckboxFixtures.GroupLegend, group.QuerySelector("fieldset > legend")?.TextContent);
        Assert.Equal(4, inputs.Count);
        Assert.True(inputs[0].HasAttribute("checked"));
        Assert.All(inputs.Skip(1), input => Assert.False(input.HasAttribute("checked")));
        Assert.Equal(CheckboxFixtures.GroupIdentifiers.Length, inputs.Select(input => input.Id).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task The_focus_and_hover_cases_force_their_state_on_the_stage()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "checkbox");

        Assert.Equal("focus", document.Case("checkbox--focus").GetAttribute("data-force-state"));
        Assert.Equal("hover", document.Case("checkbox--hover").GetAttribute("data-force-state"));
    }
}
