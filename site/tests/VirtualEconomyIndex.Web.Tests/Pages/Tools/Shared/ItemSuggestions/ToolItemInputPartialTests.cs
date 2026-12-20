using AngleSharp.Html.Parser;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.ItemSuggestions;

public sealed class ToolItemInputPartialTests
{
    private static async Task<AngleSharp.Dom.IDocument> RenderAsync(string queryString)
    {
        using var factory = new ToolItemSuggestionsApplicationFactory(new FakeSearchQuery([]), new FakeItemPageQuery(new Dictionary<string, string>()));
        using var client = factory.CreateClient();
        var html = await client.GetStringAsync(ToolItemInputTestEndpointModule.Path + queryString);
        return await new HtmlParser().ParseDocumentAsync(html);
    }

    [Fact]
    public async Task The_input_carries_the_enhancement_attributes_the_script_reads()
    {
        var document = await RenderAsync("?name=item&label=Item&value=ak-47&kind=variants");

        var input = document.QuerySelector("input#item");
        Assert.NotNull(input);
        Assert.Equal("item", input.GetAttribute("name"));
        Assert.Equal("ak-47", input.GetAttribute("value"));
        Assert.Equal("item-suggestions", input.GetAttribute("list"));
        Assert.Equal("tool-item-suggestions", input.GetAttribute("data-enhance"));
        Assert.Equal("/cs2/tools/item-suggestions.json", input.GetAttribute("data-suggestions-url"));
        Assert.Equal("variants", input.GetAttribute("data-kind"));
        Assert.Equal("text", input.GetAttribute("type"));
    }

    [Fact]
    public async Task The_datalist_is_empty_and_the_label_is_tied_to_the_input()
    {
        var document = await RenderAsync("?name=item&label=Item");

        var list = document.QuerySelector("datalist#item-suggestions");
        Assert.NotNull(list);
        Assert.Empty(list.Children);
        Assert.Equal("Item", document.QuerySelector("label.form-field__label[for=item]")?.TextContent);
        Assert.Equal("items", document.QuerySelector("input#item")?.GetAttribute("data-kind"));
    }

    [Fact]
    public async Task The_script_is_a_module_from_the_scripts_folder_and_nothing_is_inline()
    {
        var document = await RenderAsync("?name=item&label=Item");

        var script = Assert.Single(document.QuerySelectorAll("script"));
        Assert.Equal("module", script.GetAttribute("type"));
        Assert.Equal("/scripts/tool-item-suggestions.js", script.GetAttribute("src"));
        Assert.Equal(string.Empty, script.TextContent);
    }

    [Fact]
    public async Task A_field_message_marks_the_field_as_invalid_and_is_linked_to_the_input()
    {
        var document = await RenderAsync("?name=item&label=Item&error=Unknown%20item");

        Assert.Equal("error", document.QuerySelector(".form-field")?.GetAttribute("data-state"));
        Assert.Equal("true", document.QuerySelector("input#item")?.GetAttribute("aria-invalid"));
        Assert.Equal("item-error", document.QuerySelector("input#item")?.GetAttribute("aria-describedby"));
        Assert.Equal("Unknown item", document.QuerySelector("p#item-error")?.TextContent);
    }
}
