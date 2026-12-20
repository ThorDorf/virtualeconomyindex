using Microsoft.Playwright;
using VirtualEconomyIndex.EndToEnd.Visual;

namespace VirtualEconomyIndex.EndToEnd.Components.FormField;

[Collection(StyleGuideSiteCollection.Name)]
[Trait("Category", "EndToEnd")]
public sealed class FormFieldBehaviourTests(StyleGuideSiteFixture site)
{
    private const string Path = "/style-guide/form-field/";
    private const string EmailInput = "#EmailField";
    private const string OptionalInput = "#OptionalField";

    private static async Task<IPage> OpenPageAsync(IBrowserContext context)
    {
        var page = await context.NewPageAsync();
        await page.GotoAsync(Path);
        return page;
    }

    [Fact]
    public async Task Leaving_an_empty_required_field_shows_the_required_text_and_filling_it_removes_the_message()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        var input = page.Locator(EmailInput);

        await input.FillAsync(string.Empty);
        await input.FocusAsync();
        await input.BlurAsync();

        var field = page.Locator("div.form-field:has(" + EmailInput + ")");
        Assert.Equal("error", await field.GetAttributeAsync("data-state"));
        Assert.Equal("true", await input.GetAttributeAsync("aria-invalid"));
        Assert.Equal("This field is required. Enter a value.", (await field.Locator("p.form-field__error").InnerTextAsync()).Trim());
        Assert.Contains("EmailField-error", await input.GetAttributeAsync("aria-describedby") ?? string.Empty, StringComparison.Ordinal);

        await input.FillAsync("name@example.com");
        await input.BlurAsync();

        Assert.Null(await field.GetAttributeAsync("data-state"));
        Assert.Null(await input.GetAttributeAsync("aria-invalid"));
        Assert.Equal(0, await field.Locator("p.form-field__error").CountAsync());
    }

    [Fact]
    public async Task Leaving_a_malformed_email_shows_the_format_text()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        var input = page.Locator(EmailInput);

        await input.FillAsync("name@");
        await input.BlurAsync();

        var error = page.Locator("div.form-field:has(" + EmailInput + ") p.form-field__error");
        Assert.Equal("Enter an email address, for example name@example.com.", (await error.InnerTextAsync()).Trim());
        Assert.Equal(1, await error.Locator("svg").CountAsync());
    }

    [Fact]
    public async Task An_optional_field_shows_nothing_when_left_empty()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        var input = page.Locator(OptionalInput);

        await input.FocusAsync();
        await input.BlurAsync();

        Assert.Equal(0, await page.Locator("div.form-field:has(" + OptionalInput + ") p.form-field__error").CountAsync());
    }

    [Fact]
    public async Task The_error_summary_has_focus_after_load()
    {
        await using var context = await site.NewContextAsync(bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);

        var focused = await page.EvaluateAsync<string?>("() => document.activeElement && document.activeElement.getAttribute('data-enhance')");

        Assert.Equal("form-error-summary", focused);
    }

    [Fact]
    public async Task Without_JavaScript_the_server_texts_are_there_and_leaving_a_field_adds_nothing()
    {
        await using var context = await site.NewContextAsync(javaScriptEnabled: false, bypassContentSecurityPolicy: true);
        var page = await OpenPageAsync(context);
        var input = page.Locator(EmailInput);

        await input.FillAsync(string.Empty);
        await input.BlurAsync();

        Assert.Equal(1, await page.Locator("[data-style-guide-case='form-field--error'] p.form-field__error").CountAsync());
        Assert.Equal(2, await page.Locator("[data-style-guide-case='form-field--error-summary'] .form-error-summary a").CountAsync());
        Assert.Equal(0, await page.Locator("div.form-field:has(" + EmailInput + ") p.form-field__error").CountAsync());
        Assert.NotEqual("form-error-summary", await page.EvaluateAsync<string?>("() => document.activeElement && document.activeElement.getAttribute('data-enhance')"));
    }
}
