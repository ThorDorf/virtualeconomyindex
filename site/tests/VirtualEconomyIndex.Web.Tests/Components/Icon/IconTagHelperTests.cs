using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Tests.Components.Icon;

public sealed class IconTagHelperTests
{
    [Theory]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(24)]
    [InlineData(32)]
    public async Task Writes_an_svg_that_references_the_named_symbol_at_each_size(int size)
    {
        var html = await RenderAsync(IconNames.Search, size);

        var expectedSize = size.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(
            $"<svg class=\"icon icon--{expectedSize}\" width=\"{expectedSize}\" height=\"{expectedSize}\" aria-hidden=\"true\" focusable=\"false\"><use href=\"/images/icons.svg#search\"/></svg>",
            html);
    }

    [Fact]
    public async Task Defaults_to_size_16_when_no_size_is_given()
    {
        var html = await RenderAsync(IconNames.Check);

        Assert.Equal(
            "<svg class=\"icon icon--16\" width=\"16\" height=\"16\" aria-hidden=\"true\" focusable=\"false\"><use href=\"/images/icons.svg#check\"/></svg>",
            html);
    }

    [Fact]
    public async Task Writes_the_hyphenated_name_of_a_symbol_in_the_reference()
    {
        var html = await RenderAsync(IconNames.AlertTriangle, 20);

        Assert.Contains("<use href=\"/images/icons.svg#alert-triangle\"/>", html, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Throws_an_exception_that_names_an_unknown_icon()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => RenderAsync("no-such-icon", 16));

        Assert.Contains("no-such-icon", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Throws_an_exception_for_a_size_that_is_not_allowed()
    {
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => RenderAsync(IconNames.Search, 18));

        Assert.Contains("18", exception.Message, StringComparison.Ordinal);
    }

    private static async Task<string> RenderAsync(string name, int? size = null)
    {
        var helper = new IconTagHelper { Name = name };
        if (size is int value)
        {
            helper.Size = value;
        }

        var context = new TagHelperContext(
            "icon",
            new TagHelperAttributeList(),
            new Dictionary<object, object>(),
            Guid.NewGuid().ToString("N"));
        var output = new TagHelperOutput(
            "icon",
            new TagHelperAttributeList(),
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        helper.Process(context, output);

        return RenderOutput(output);
    }

    private static string RenderOutput(TagHelperOutput output)
    {
        var attributes = string.Concat(output.Attributes.Select(attribute =>
            $" {attribute.Name}=\"{attribute.Value}\""));
        return $"<{output.TagName}{attributes}>{output.Content.GetContent()}</{output.TagName}>";
    }
}
