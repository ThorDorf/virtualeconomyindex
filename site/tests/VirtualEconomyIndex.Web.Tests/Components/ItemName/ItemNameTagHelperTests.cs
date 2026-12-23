using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.TagHelpers;

namespace VirtualEconomyIndex.Web.Tests.Components.ItemName;

public sealed class ItemNameTagHelperTests
{
    [Theory]
    [InlineData("Kilowatt Case", "Kilowatt Case")]
    [InlineData("AK-47 | Redline", "<span class=\"item-name__part\"><span class=\"item-name__bar\">AK-47 |</span></span> <span class=\"item-name__part\">Redline</span>")]
    [InlineData("★ Karambit", "Karambit")]
    [InlineData("Sir Darryl | <b>", "<span class=\"item-name__part\">Sir <span class=\"item-name__bar\">Darryl |</span></span> <span class=\"item-name__part\">&lt;b&gt;</span>")]
    public void A_name_breaks_after_the_bar_and_is_encoded(string name, string expected)
    {
        var context = new TagHelperContext([], new Dictionary<object, object>(), "test");
        var output = new TagHelperOutput("item-name", [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        new ItemNameTagHelper { Text = name }.Process(context, output);

        Assert.Null(output.TagName);
        Assert.Equal(expected, output.Content.GetContent());
    }
}
