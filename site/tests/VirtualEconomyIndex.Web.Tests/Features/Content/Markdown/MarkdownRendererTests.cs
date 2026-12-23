using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.Markdown;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.Markdown;

public sealed class MarkdownRendererTests
{
    private readonly MarkdownRenderer renderer = new(Options.Create(new ContentOptions()));

    [Fact]
    public void A_link_to_a_page_that_is_not_published_is_shown_as_text()
    {
        var renderer = new MarkdownRenderer(Options.Create(new ContentOptions { UnpublishedPaths = ["/cs2/tools/float-ranges/"] }));

        var html = Assert.Single(renderer.Render("Use the [**float** ranges](/cs2/tools/float-ranges/#wear) tool or [all tools](/cs2/tools/).").Blocks).Html;

        Assert.Equal("<p>Use the <strong>float</strong> ranges tool or <a href=\"/cs2/tools/\">all tools</a>.</p>", html);
    }

    [Fact]
    public void A_script_element_in_the_source_is_shown_as_text()
    {
        var rendering = renderer.Render("Hello <script>alert(1)</script> world\n\n<div onclick=\"x()\">block</div>");

        var html = string.Concat(rendering.Blocks.Select(block => block.Html));
        Assert.DoesNotContain("<script", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<div", html, StringComparison.Ordinal);
        Assert.Contains("&lt;script&gt;", html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_pipe_table_renders_as_a_table()
    {
        var rendering = renderer.Render("| a | b |\n|---|---|\n| 1 | 2 |");

        var block = Assert.Single(rendering.Blocks);
        Assert.Contains("<table>", block.Html, StringComparison.Ordinal);
        Assert.Equal(MarkdownBlockKind.Other, block.Kind);
    }

    [Fact]
    public void Two_equal_headings_get_different_identifiers_that_match_the_block_html()
    {
        var rendering = renderer.Render("## Fees\n\ntext\n\n## Fees\n\n### Detail\n");

        Assert.Equal(2, rendering.Headings.Count);
        Assert.NotEqual(rendering.Headings[0].Identifier, rendering.Headings[1].Identifier);
        Assert.All(rendering.Headings, heading =>
        {
            Assert.Equal("Fees", heading.Text);
            Assert.Equal(2, heading.Level);
            Assert.Contains($"id=\"{heading.Identifier}\"", rendering.Blocks.Single(block => block.Html.Contains($"id=\"{heading.Identifier}\"", StringComparison.Ordinal)).Html, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void Block_kinds_follow_the_top_level_block()
    {
        var rendering = renderer.Render("# Title\n\nA paragraph.\n\n- one\n- two\n");

        Assert.Equal(
            [MarkdownBlockKind.Heading, MarkdownBlockKind.Paragraph, MarkdownBlockKind.Other],
            rendering.Blocks.Select(block => block.Kind).ToArray());
        Assert.Empty(rendering.Headings);
    }

    [Fact]
    public void External_links_get_noopener_and_internal_links_are_unchanged()
    {
        var rendering = renderer.Render("[out](https://example.com/a) and [in](/cs2/items/x/) and <https://example.org>");

        var html = Assert.Single(rendering.Blocks).Html;
        Assert.Contains("<a href=\"https://example.com/a\" rel=\"noopener\">out</a>", html, StringComparison.Ordinal);
        Assert.Contains("<a href=\"/cs2/items/x/\">in</a>", html, StringComparison.Ordinal);
        Assert.Contains("<a href=\"https://example.org\" rel=\"noopener\">https://example.org</a>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void A_link_with_a_script_scheme_is_neutralised()
    {
        var html = Assert.Single(renderer.Render("[x](javascript:alert(1))").Blocks).Html;

        Assert.DoesNotContain("javascript", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void The_alignment_of_a_table_column_is_a_class_because_the_security_policy_blocks_inline_styles()
    {
        var html = Assert.Single(renderer.Render("| Name | Price | Note |\n| :--- | ---: | :---: |\n| A | 1 | x |\n").Blocks).Html;

        Assert.DoesNotContain("style=", html, StringComparison.Ordinal);
        Assert.Contains("<th class=\"align-end\">Price</th>", html, StringComparison.Ordinal);
        Assert.Contains("<td class=\"align-end\">1</td>", html, StringComparison.Ordinal);
        Assert.Contains("<td class=\"align-center\">x</td>", html, StringComparison.Ordinal);
        Assert.Contains("<td>A</td>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Words_are_counted_across_blocks()
    {
        var rendering = renderer.Render("## Two words\n\nOne *two* three.\n\n- four\n- five six\n");

        Assert.Equal(8, rendering.WordCount);
    }

    [Fact]
    public void Empty_source_gives_no_blocks()
    {
        var rendering = renderer.Render(string.Empty);

        Assert.Empty(rendering.Blocks);
        Assert.Equal(0, rendering.WordCount);
    }
}
