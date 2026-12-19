using VirtualEconomyIndex.Web.Components.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.StyleGuide;

public sealed class TokenCssParserTests
{
    [Fact]
    public void Custom_properties_of_each_top_level_block_are_read_and_comments_are_ignored()
    {
        const string css = """
            /* header { --ignored: 1; } */
            @theme static {
              --color-*: initial;
              --color-canvas: #0d1117; /* trailing */
              --ease-standard: cubic-bezier(0.2, 0, 0, 1);
            }
            [data-theme="light"] { --color-canvas: #f5f7fa; }
            """;

        var blocks = TokenCssParser.Parse(css);

        Assert.Equal(["@theme static", "[data-theme=\"light\"]"], blocks.Select(block => block.Selector).ToArray());
        Assert.Equal(new Dictionary<string, string>
        {
            ["--color-canvas"] = "#0d1117",
            ["--ease-standard"] = "cubic-bezier(0.2, 0, 0, 1)",
        }, blocks[0].Declarations);
        Assert.Equal("#f5f7fa", blocks[1].Declarations["--color-canvas"]);
    }

    [Fact]
    public void Blocks_inside_a_media_rule_are_skipped()
    {
        const string css = """
            :root { --duration-fast: 120ms; }
            @media (prefers-reduced-motion: reduce) {
              :root { --duration-fast: 0.01ms; }
            }
            """;

        var blocks = TokenCssParser.Parse(css);

        var block = Assert.Single(blocks);
        Assert.Equal("120ms", block.Declarations["--duration-fast"]);
    }

    [Fact]
    public void A_block_that_is_never_closed_is_a_format_error()
    {
        Assert.Throws<FormatException>(() => TokenCssParser.Parse(":root { --a: 1;"));
    }
}
