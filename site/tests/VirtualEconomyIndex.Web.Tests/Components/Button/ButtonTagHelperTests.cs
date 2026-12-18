using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.Button;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Tests.Components.Button;

public sealed class ButtonTagHelperTests
{
    [Fact]
    public async Task Writes_the_classes_of_the_variant_and_size_and_removes_the_button_attributes()
    {
        var output = await RunAsync(
            "button",
            new ButtonTagHelper { Variant = ButtonVariant.Primary },
            new TagHelperAttributeList { { "button-variant", "Primary" } },
            "Create alert");

        Assert.Equal("button", output.TagName);
        Assert.Equal("button button--primary button--medium", output.Attributes["class"].Value?.ToString());
        Assert.False(output.Attributes.ContainsName("button-variant"));
        Assert.False(output.Attributes.ContainsName("button-size"));
        Assert.False(output.Attributes.ContainsName("button-icon"));
        Assert.False(output.Attributes.ContainsName("button-loading"));
    }

    [Theory]
    [InlineData(ButtonVariant.Secondary, ButtonSize.Small, "button button--secondary button--small")]
    [InlineData(ButtonVariant.Tertiary, ButtonSize.Large, "button button--tertiary button--large")]
    [InlineData(ButtonVariant.Destructive, ButtonSize.Medium, "button button--destructive button--medium")]
    public async Task Uses_lowercase_names_for_every_variant_and_size(ButtonVariant variant, ButtonSize size, string expectedClass)
    {
        var output = await RunAsync(
            "button",
            new ButtonTagHelper { Variant = variant, Size = size },
            new TagHelperAttributeList(),
            "Label");

        Assert.Equal(expectedClass, output.Attributes["class"].Value?.ToString());
    }

    [Fact]
    public async Task Keeps_the_element_of_a_link()
    {
        var output = await RunAsync(
            "a",
            new ButtonTagHelper { Variant = ButtonVariant.Tertiary },
            new TagHelperAttributeList { { "href", "/cs2/" } },
            "Link");

        Assert.Equal("a", output.TagName);
        Assert.Equal("button button--tertiary button--medium", output.Attributes["class"].Value?.ToString());
        Assert.Equal("/cs2/", output.Attributes["href"].Value?.ToString());
    }

    [Fact]
    public async Task Prepends_the_icon_at_sixteen_pixels()
    {
        var output = await RunAsync(
            "button",
            new ButtonTagHelper { Variant = ButtonVariant.Primary, Icon = IconNames.Download },
            new TagHelperAttributeList(),
            "Import");

        Assert.Equal(
            "<svg class=\"icon icon--16 button__icon\" width=\"16\" height=\"16\" aria-hidden=\"true\" focusable=\"false\"><use href=\"/images/icons.svg#download\"/></svg>",
            output.PreContent.GetContent());
        Assert.False(output.Attributes.ContainsName("aria-busy"));
        Assert.False(output.Attributes.ContainsName("disabled"));
    }

    [Fact]
    public async Task A_loading_button_is_busy_and_disabled_and_shows_the_loader_instead_of_the_icon()
    {
        var output = await RunAsync(
            "button",
            new ButtonTagHelper { Variant = ButtonVariant.Primary, Icon = IconNames.Download, Loading = true },
            new TagHelperAttributeList(),
            "Import");

        Assert.Equal("true", output.Attributes["aria-busy"].Value?.ToString());
        Assert.True(output.Attributes.ContainsName("disabled"));
        var preContent = output.PreContent.GetContent();
        Assert.Contains("#loader\"", preContent, StringComparison.Ordinal);
        Assert.DoesNotContain("#download", preContent, StringComparison.Ordinal);
        Assert.Contains("button__icon--spinner", preContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_loading_button_without_an_icon_still_shows_the_loader()
    {
        var output = await RunAsync(
            "button",
            new ButtonTagHelper { Variant = ButtonVariant.Secondary, Loading = true },
            new TagHelperAttributeList { { "aria-label", "Saving" } },
            string.Empty);

        Assert.Contains("#loader\"", output.PreContent.GetContent(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_icon_only_button_gets_the_class_and_keeps_its_aria_label()
    {
        var output = await RunAsync(
            "button",
            new ButtonTagHelper { Variant = ButtonVariant.Secondary, Icon = IconNames.Search },
            new TagHelperAttributeList { { "aria-label", "Search items" } },
            string.Empty);

        Assert.Equal("button button--secondary button--medium button--icon-only", output.Attributes["class"].Value?.ToString());
        Assert.Equal("Search items", output.Attributes["aria-label"].Value?.ToString());
    }

    [Fact]
    public async Task An_icon_only_button_without_an_aria_label_throws()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(
            "button",
            new ButtonTagHelper { Variant = ButtonVariant.Secondary, Icon = IconNames.Search },
            new TagHelperAttributeList(),
            string.Empty));

        Assert.Contains("aria-label", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_loading_button_without_content_and_without_an_aria_label_throws()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(
            "button",
            new ButtonTagHelper { Variant = ButtonVariant.Primary, Loading = true },
            new TagHelperAttributeList(),
            string.Empty));
    }

    [Fact]
    public async Task An_unknown_icon_throws_and_names_the_icon()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => RunAsync(
            "button",
            new ButtonTagHelper { Variant = ButtonVariant.Primary, Icon = "no-such-icon" },
            new TagHelperAttributeList(),
            "Label"));

        Assert.Contains("no-such-icon", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_class_written_by_the_author_is_kept_after_the_button_classes()
    {
        var output = await RunAsync(
            "button",
            new ButtonTagHelper { Variant = ButtonVariant.Primary },
            new TagHelperAttributeList { { "class", "extra" } },
            "Label");

        Assert.Equal("button button--primary button--medium extra", output.Attributes["class"].Value?.ToString());
    }

    private static async Task<TagHelperOutput> RunAsync(
        string tagName,
        ButtonTagHelper helper,
        TagHelperAttributeList attributes,
        string content)
    {
        var context = new TagHelperContext(
            tagName,
            new TagHelperAttributeList(),
            new Dictionary<object, object>(),
            Guid.NewGuid().ToString("N"));
        var output = new TagHelperOutput(
            tagName,
            attributes,
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent().SetHtmlContent(content)));

        await helper.ProcessAsync(context, output);
        return output;
    }
}
