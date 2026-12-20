using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Pages.Glossary.Terms;
using static VirtualEconomyIndex.Web.Tests.Pages.Glossary.Terms.GlossaryTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Glossary.Terms;

public sealed class GlossaryBodySplitterTests
{
    [Fact]
    public void The_explanation_ends_at_the_example_heading_and_the_related_terms_are_dropped()
    {
        var body = Body(
            Heading("Explanation"),
            Paragraph("Why it matters."),
            Heading("Example"),
            Paragraph("A worked example."),
            Heading("Related terms"),
            Paragraph("A list the layout renders itself."));

        var parts = GlossaryBodySplitter.Split(body, ShortDefinition);

        Assert.Equal(["<h2 id=\"explanation\">Explanation</h2>", "<p>Why it matters.</p>"], Html(parts.Explanation));
        Assert.Equal(["<p>A worked example.</p>"], Html(parts.Example));
        Assert.Null(parts.LiveExample);
    }

    [Fact]
    public void A_block_short_code_under_the_example_is_the_live_example()
    {
        var table = new PartialContentSegment("~/Pages/Shared/_Table.cshtml", new object());
        var body = Body(Paragraph("Explanation."), Heading("Example"), Paragraph("Text."), table, Heading("Related terms"));

        var parts = GlossaryBodySplitter.Split(body, ShortDefinition);

        Assert.Equal(["<p>Text.</p>"], Html(parts.Example));
        Assert.Same(table, Assert.Single(parts.LiveExample!.Segments));
    }

    [Fact]
    public void An_opening_paragraph_that_repeats_the_short_definition_is_dropped()
    {
        var body = Body(Paragraph(ShortDefinition), Heading("Explanation"), Paragraph("More."));

        var parts = GlossaryBodySplitter.Split(body, ShortDefinition);

        Assert.Equal(["<h2 id=\"explanation\">Explanation</h2>", "<p>More.</p>"], Html(parts.Explanation));
    }

    [Fact]
    public void An_opening_paragraph_that_differs_from_the_short_definition_is_kept()
    {
        var parts = GlossaryBodySplitter.Split(Body(Paragraph("Another opening."), Heading("Example")), ShortDefinition);

        Assert.Equal(["<p>Another opening.</p>"], Html(parts.Explanation));
        Assert.Empty(parts.Example.Segments);
    }

    [Fact]
    public void A_body_without_template_headings_is_all_explanation()
    {
        var parts = GlossaryBodySplitter.Split(Body(Paragraph("One."), Heading("Other"), Paragraph("Two.")), null);

        Assert.Equal(3, parts.Explanation.Segments.Count);
        Assert.Empty(parts.Example.Segments);
    }

    private static List<string> Html(ContentBody body) =>
        body.Segments.OfType<HtmlContentSegment>().Select(segment => segment.Html.ToString()!).ToList();
}
