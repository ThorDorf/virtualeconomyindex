using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Tests.Layout;

public sealed class PageScriptRegistryTests
{
    [Fact]
    public void Keeps_the_order_in_which_scripts_were_first_required()
    {
        using var environment = new TestWebHostEnvironment("price-chart", "menu", "relative-time");
        var registry = new PageScriptRegistry(environment);

        registry.Require("menu");
        registry.Require("price-chart");
        registry.Require("relative-time");

        Assert.Equal(["menu", "price-chart", "relative-time"], registry.RequiredScriptNames);
    }

    [Fact]
    public void Lists_a_script_required_several_times_once()
    {
        using var environment = new TestWebHostEnvironment("menu", "toast");
        var registry = new PageScriptRegistry(environment);

        registry.Require("menu");
        registry.Require("toast");
        registry.Require("menu");
        registry.Require("menu");

        Assert.Equal(["menu", "toast"], registry.RequiredScriptNames);
    }

    [Fact]
    public void Starts_empty()
    {
        using var environment = new TestWebHostEnvironment();

        Assert.Empty(new PageScriptRegistry(environment).RequiredScriptNames);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Menu")]
    [InlineData("price_chart")]
    [InlineData("price-chart.js")]
    [InlineData("-menu")]
    [InlineData("menu-")]
    [InlineData("1menu")]
    [InlineData("../menu")]
    [InlineData("scripts/menu")]
    [InlineData("price--chart")]
    public void Throws_for_an_invalid_name(string scriptName)
    {
        using var environment = new TestWebHostEnvironment("menu", "price-chart");
        var registry = new PageScriptRegistry(environment);

        Assert.Throws<InvalidOperationException>(() => registry.Require(scriptName));
        Assert.Empty(registry.RequiredScriptNames);
    }

    [Theory]
    [InlineData("menu")]
    [InlineData("price-chart")]
    [InlineData("header-menu2")]
    [InlineData("a-1")]
    public void Accepts_lowercase_words_joined_by_hyphens(string scriptName)
    {
        using var environment = new TestWebHostEnvironment(scriptName);
        var registry = new PageScriptRegistry(environment);

        registry.Require(scriptName);

        Assert.Equal([scriptName], registry.RequiredScriptNames);
    }

    [Fact]
    public void Throws_for_a_name_without_a_script_file()
    {
        using var environment = new TestWebHostEnvironment("menu");
        var registry = new PageScriptRegistry(environment);

        var exception = Assert.Throws<InvalidOperationException>(() => registry.Require("unknown-script"));

        Assert.Contains("unknown-script", exception.Message, StringComparison.Ordinal);
        Assert.Empty(registry.RequiredScriptNames);
    }
}
