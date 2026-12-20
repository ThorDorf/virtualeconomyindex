using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.FormField;

public sealed class FormFieldMarkupTests : IDisposable
{
    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Theory]
    [InlineData("form-field--text", "TextField", "text")]
    [InlineData("form-field--email", "EmailField", "email")]
    [InlineData("form-field--number", "NumberField", "text")]
    [InlineData("form-field--url", "UrlField", "url")]
    public async Task Each_type_writes_the_label_tied_to_the_input_by_for(string caseName, string name, string inputType)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var field = document.Case(caseName).QuerySelector("div.form-field")!;

        var input = field.QuerySelector("input.form-field__input")!;
        var label = field.QuerySelector("label.form-field__label")!;
        Assert.Equal(name, input.GetAttribute("name"));
        Assert.Equal(name, input.Id);
        Assert.Equal(input.Id, label.GetAttribute("for"));
        Assert.Equal(inputType, input.GetAttribute("type"));
        Assert.False(string.IsNullOrWhiteSpace(label.TextContent));
        Assert.False(input.HasAttribute("placeholder"));
        Assert.True(input.HasAttribute("required"));
        Assert.False(field.HasAttribute("data-state"));
        Assert.False(input.HasAttribute("aria-invalid"));
        Assert.False(input.HasAttribute("aria-describedby"));
        Assert.Equal("form-validation", field.GetAttribute("data-enhance"));
    }

    [Fact]
    public async Task Email_sets_the_email_autocomplete_and_the_other_types_set_none()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        Assert.Equal("email", document.Case("form-field--email").QuerySelector("input")!.GetAttribute("autocomplete"));
        Assert.False(document.Case("form-field--text").QuerySelector("input")!.HasAttribute("autocomplete"));
    }

    [Fact]
    public async Task Number_is_a_text_input_with_decimal_input_mode_and_the_numeric_class()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var input = document.Case("form-field--number").QuerySelector("input")!;

        Assert.Equal("text", input.GetAttribute("type"));
        Assert.Equal("decimal", input.GetAttribute("inputmode"));
        Assert.Equal("form-field__input numeric", input.GetAttribute("class"));
        Assert.Equal("12.50", input.GetAttribute("value"));
        Assert.False(document.Case("form-field--text").QuerySelector("input")!.HasAttribute("inputmode"));
    }

    [Fact]
    public async Task Help_is_described_by_the_input_and_only_help_is_listed()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var field = document.Case("form-field--with-help").QuerySelector("div.form-field")!;

        var input = field.QuerySelector("input")!;
        var help = field.QuerySelector("p.form-field__help")!;
        Assert.Equal("In US dollars.", help.TextContent.Trim());
        Assert.Equal(help.Id, input.GetAttribute("aria-describedby"));
        Assert.Null(field.QuerySelector(".form-field__error"));
    }

    [Fact]
    public async Task The_suffix_is_inside_the_control_next_to_the_input()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var control = document.Case("form-field--with-suffix").QuerySelector("div.form-field > div.form-field__control")!;

        Assert.NotNull(control.QuerySelector("input.form-field__input"));
        Assert.Equal("%", control.QuerySelector("span.form-field__suffix")!.TextContent);
        Assert.Null(document.Case("form-field--text").QuerySelector(".form-field__control"));
    }

    [Fact]
    public async Task An_optional_field_says_so_in_its_label_and_a_required_one_does_not()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var optional = document.Case("form-field--optional");
        var required = document.Case("form-field--text");

        Assert.Equal("Note (optional)", optional.QuerySelector("label")!.TextContent.Trim());
        Assert.False(optional.QuerySelector("input")!.HasAttribute("required"));
        Assert.DoesNotContain("optional", required.QuerySelector("label")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_error_sets_the_state_the_invalid_flag_and_the_icon_and_lists_help_then_error()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var field = document.Case("form-field--error").QuerySelector("div.form-field")!;

        Assert.Equal("error", field.GetAttribute("data-state"));
        var input = field.QuerySelector("input")!;
        Assert.Equal("true", input.GetAttribute("aria-invalid"));
        var error = field.QuerySelector("p.form-field__error")!;
        var help = field.QuerySelector("p.form-field__help")!;
        Assert.Equal($"{help.Id} {error.Id}", input.GetAttribute("aria-describedby"));
        Assert.Equal("Enter a price above 0.", error.TextContent.Trim());
        Assert.Equal("/images/icons.svg#alert-circle", error.QuerySelector(":scope > svg use")!.GetAttribute("href"));
        Assert.Equal(error.FirstElementChild, error.QuerySelector("svg"));
    }

    [Fact]
    public async Task A_required_field_carries_the_texts_the_script_shows()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var email = document.Case("form-field--email").QuerySelector("input")!;
        var optional = document.Case("form-field--optional").QuerySelector("input")!;

        Assert.Equal("This field is required. Enter a value.", email.GetAttribute("data-error-required"));
        Assert.Equal("Enter an email address, for example name@example.com.", email.GetAttribute("data-error-format"));
        Assert.False(optional.HasAttribute("data-error-required"));
        Assert.False(optional.HasAttribute("data-error-format"));
    }

    [Fact]
    public async Task The_disabled_case_disables_the_input_through_its_fieldset()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var stage = document.Case("form-field--disabled");

        Assert.Equal("fieldset", stage.QuerySelector("div.form-field")!.ParentElement!.LocalName);
        Assert.True(stage.QuerySelector("fieldset")!.HasAttribute("disabled"));
    }

    [Fact]
    public async Task The_focus_case_forces_the_focus_state_on_its_stage()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        Assert.Equal("focus", document.Case("form-field--focus").GetAttribute("data-force-state"));
    }

    [Fact]
    public async Task The_summary_is_an_alert_with_one_link_per_error_to_its_field()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var stage = document.Case("form-field--error-summary");

        var summary = stage.QuerySelector("div.form-error-summary")!;
        Assert.Equal("alert", summary.GetAttribute("role"));
        Assert.Equal("-1", summary.GetAttribute("tabindex"));
        Assert.Equal("form-error-summary", summary.GetAttribute("data-enhance"));
        Assert.False(string.IsNullOrWhiteSpace(summary.QuerySelector(".form-error-summary__title")!.TextContent));
        var links = summary.QuerySelectorAll("a");
        Assert.Equal(["#SummaryEmailField", "#SummaryPriceField"], links.Select(link => link.GetAttribute("href")).Order(StringComparer.Ordinal));
        Assert.Equal(["Enter a price above 0.", "Enter an email address, for example name@example.com."], links.Select(link => link.TextContent.Trim()).Order(StringComparer.Ordinal));
        Assert.All(links, link => Assert.NotNull(stage.QuerySelector(link.GetAttribute("href")!)));
        Assert.Equal(2, stage.QuerySelectorAll("div.form-field[data-state='error']").Length);
    }

    [Fact]
    public async Task Other_cases_show_no_summary_and_no_error_because_each_case_clears_the_model_state()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        Assert.Single(document.Document.QuerySelectorAll(".form-error-summary"));
        Assert.Equal(3, document.Document.QuerySelectorAll(".form-field__error").Length);
    }

    [Fact]
    public async Task Every_field_identifier_on_the_page_is_unique_and_the_script_is_required()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "form-field");

        var identifiers = document.Document.QuerySelectorAll("input").Select(input => input.Id).ToList();
        Assert.Equal(identifiers.Count, identifiers.Distinct(StringComparer.Ordinal).Count());
        var sources = document.Document.QuerySelectorAll("script[type='module']").Select(script => script.GetAttribute("src")!);
        Assert.Contains(sources, source => source.StartsWith("/scripts/form-validation.js", StringComparison.Ordinal));
        Assert.Empty(document.Document.QuerySelectorAll("form-field, vc\\:form-field"));
    }
}
