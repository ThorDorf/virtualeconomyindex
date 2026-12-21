using VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

#pragma warning disable CA1716 // The namespace name is fixed by the component convention (C1): Components.{Name}.
namespace VirtualEconomyIndex.Web.Tests.Components.Select;

/// <summary>Markup of every Select case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class SelectMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "select--default",
        "select--selected",
        "select--with-help",
        "select--error",
        "select--disabled",
        "select--hover",
        "select--focus",
        "select--long-option",
    ];

    [Fact]
    public async Task Every_case_is_shown_in_the_style_guide_entry()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        foreach (var caseName in CaseNames)
        {
            Assert.NotNull(document.Case(caseName));
        }
    }

    [Fact]
    public async Task Each_select_is_a_native_select_inside_the_frame_with_its_label()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        foreach (var caseName in CaseNames)
        {
            var frame = document.Case(caseName).QuerySelector("div.select");
            var label = frame?.QuerySelector("label.select__label");
            var select = frame?.QuerySelector("select.select__control");

            Assert.NotNull(frame);
            Assert.NotNull(label);
            Assert.NotNull(select);
            Assert.Equal(select.Id, label.GetAttribute("for"));
            Assert.StartsWith(SelectFixtures.Label, label.TextContent, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Every_option_of_the_select_is_listed_with_its_value()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        var options = document.Case("select--default").QuerySelectorAll("select.select__control > option");

        Assert.Equal(SelectFixtures.Options.Count, options.Length);
        for (var index = 0; index < options.Length; index++)
        {
            Assert.Equal(SelectFixtures.Options[index].Value, options[index].GetAttribute("value"));
            Assert.Equal(SelectFixtures.Options[index].Text, options[index].TextContent);
        }
    }

    [Fact]
    public async Task The_selected_case_marks_the_option_that_the_model_value_names()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        var selected = document.Case("select--selected").QuerySelectorAll("option[selected]");

        Assert.Single(selected);
        Assert.Equal(SelectFixtures.SelectedValue, selected[0].GetAttribute("value"));
    }

    [Fact]
    public async Task The_default_case_marks_no_option_as_selected()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        Assert.Empty(document.Case("select--default").QuerySelectorAll("option[selected]"));
    }

    [Fact]
    public async Task The_help_text_is_linked_to_the_select_by_aria_describedby()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        var select = document.Case("select--with-help").QuerySelector("select.select__control");
        var help = document.Case("select--with-help").QuerySelector("p.select__help");

        Assert.NotNull(help);
        Assert.Equal(SelectFixtures.Help, help.TextContent);
        Assert.Equal(help.Id, select?.GetAttribute("aria-describedby"));
    }

    [Fact]
    public async Task The_error_case_marks_the_frame_and_links_the_error_text_to_the_select()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        var errorCase = document.Case("select--error");
        var select = errorCase.QuerySelector("select.select__control");
        var error = errorCase.QuerySelector("p.select__error");

        Assert.Equal("error", errorCase.QuerySelector("div.select")?.GetAttribute("data-state"));
        Assert.Equal("true", select?.GetAttribute("aria-invalid"));
        Assert.NotNull(error);
        Assert.Contains(SelectFixtures.Error, error?.TextContent, StringComparison.Ordinal);
        Assert.Equal("/images/icons.svg#alert-circle", error?.QuerySelector(":scope > svg use")?.GetAttribute("href"));
        Assert.NotNull(error);
        Assert.NotNull(error.Id);
        Assert.Contains(error.Id, select?.GetAttribute("aria-describedby") ?? string.Empty, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Cases_without_an_error_carry_no_error_state_or_error_text()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        foreach (var caseName in CaseNames.Where(name => name != "select--error"))
        {
            var caseElement = document.Case(caseName);
            Assert.False(caseElement.QuerySelector("div.select")?.HasAttribute("data-state"));
            Assert.Null(caseElement.QuerySelector("p.select__error"));
            Assert.False(caseElement.QuerySelector("select.select__control")?.HasAttribute("aria-invalid"));
        }
    }

    [Fact]
    public async Task The_disabled_case_disables_the_select_through_its_fieldset()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        var disabledCase = document.Case("select--disabled");

        Assert.True(disabledCase.QuerySelector("fieldset")?.HasAttribute("disabled"));
    }

    [Fact]
    public async Task The_hover_and_focus_cases_force_their_state_on_the_stage()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        Assert.Equal("hover", document.Case("select--hover").GetAttribute("data-force-state"));
        Assert.Equal("focus", document.Case("select--focus").GetAttribute("data-force-state"));
    }

    [Fact]
    public async Task The_long_option_case_keeps_the_full_option_text()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        var option = document.Case("select--long-option").QuerySelector($"option[value='{SelectFixtures.LongOptionValue}']");

        Assert.Equal(SelectFixtures.LongOptionText, option?.TextContent);
        Assert.True(option?.HasAttribute("selected"));
    }

    [Fact]
    public async Task Each_case_has_unique_identifiers_and_no_script_hook()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "select");

        var identifiers = new List<string>();
        foreach (var caseName in CaseNames)
        {
            var select = document.Case(caseName).QuerySelector("select.select__control");
            identifiers.Add(select?.Id ?? string.Empty);
            Assert.False(select?.HasAttribute("data-enhance"));
        }

        Assert.Equal(CaseNames.Length, identifiers.Distinct(StringComparer.Ordinal).Count());
    }
}
#pragma warning restore CA1716
