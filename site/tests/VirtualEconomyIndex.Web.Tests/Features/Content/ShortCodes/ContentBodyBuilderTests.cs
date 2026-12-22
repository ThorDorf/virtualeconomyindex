using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.Markdown;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Features.Content.ShortCodes;

public sealed class ContentBodyBuilderTests
{
    private const string MissingValueMark = "\u2014";
    private const string ChartPartialPath = "~/Pages/EditorialBlocks/Charts/_Chart.cshtml";

    private static readonly ShortCodeContext Context = new("/learn/cs2-prices/", "cs2");

    private readonly CapturingLogger<ContentBodyBuilder> logger = new();

    [Fact]
    public async Task An_inline_code_is_replaced_inside_its_paragraph()
    {
        var builder = CreateBuilder(Price("$31.20"));

        var body = await builder.BuildAsync("The price is {{price:ak-47-redline}} today.", Context, CancellationToken.None);

        var segment = Assert.IsType<HtmlContentSegment>(Assert.Single(body.Segments));
        Assert.True(segment.IsParagraph);
        Assert.Equal("<p>The price is <data value=\"31.20\">$31.20</data> today.</p>", Html(segment));
        Assert.Empty(body.UnresolvedCodes);
        AssertNoTokenCharacters(body);
    }

    [Fact]
    public async Task A_block_code_alone_on_its_line_becomes_a_partial_segment()
    {
        var model = new object();
        var chartResolver = new FakeShortCodeResolver("chart", _ => new BlockShortCodeResult(ChartPartialPath, model));
        var builder = CreateBuilder(chartResolver);

        var body = await builder.BuildAsync("Intro.\n\n{{chart:item:ak-47-redline:90-days}}\n\nOutro.", Context, CancellationToken.None);

        Assert.Equal(3, body.Segments.Count);
        Assert.Equal("<p>Intro.</p>", Html(Assert.IsType<HtmlContentSegment>(body.Segments[0])));
        var partial = Assert.IsType<PartialContentSegment>(body.Segments[1]);
        Assert.Equal(ChartPartialPath, partial.PartialPath);
        Assert.Same(model, partial.Model);
        Assert.Equal("<p>Outro.</p>", Html(Assert.IsType<HtmlContentSegment>(body.Segments[2])));
        var invocation = Assert.Single(chartResolver.Resolved);
        Assert.True(invocation.IsBlock);
        Assert.Equal(["item", "ak-47-redline", "90-days"], invocation.Arguments);
        AssertNoTokenCharacters(body);
    }

    [Fact]
    public async Task A_code_inside_a_table_cell_is_replaced_inline()
    {
        var builder = CreateBuilder(Price("$31.20"));

        var body = await builder.BuildAsync("| Item | Price |\n|---|---|\n| AK-47 Redline | {{price:ak-47-redline}} |\n", Context, CancellationToken.None);

        var segment = Assert.IsType<HtmlContentSegment>(Assert.Single(body.Segments));
        Assert.False(segment.IsParagraph);
        Assert.Contains("<td><data value=\"31.20\">$31.20</data></td>", Html(segment), StringComparison.Ordinal);
        Assert.Empty(body.UnresolvedCodes);
        AssertNoTokenCharacters(body);
    }

    [Fact]
    public async Task An_unknown_inline_code_shows_the_missing_value_and_is_logged()
    {
        var builder = CreateBuilder(Price("$31.20"));

        var body = await builder.BuildAsync("Value: {{no-such-code:x}}.", Context, CancellationToken.None);

        var html = Html(Assert.IsType<HtmlContentSegment>(Assert.Single(body.Segments)));
        Assert.Contains(MissingValueMark, html, StringComparison.Ordinal);
        Assert.Contains("No data", html, StringComparison.Ordinal);
        Assert.Equal(["{{no-such-code:x}}"], body.UnresolvedCodes);
        AssertWarning("{{no-such-code:x}}");
        AssertNoTokenCharacters(body);
    }

    [Fact]
    public async Task An_unknown_block_code_gives_no_segment_and_is_logged()
    {
        var builder = CreateBuilder();

        var body = await builder.BuildAsync("Intro.\n\n{{table:case-returns}}\n\nOutro.", Context, CancellationToken.None);

        Assert.Equal(["<p>Intro.</p>", "<p>Outro.</p>"], body.Segments.Select(segment => Html(Assert.IsType<HtmlContentSegment>(segment))));
        Assert.Equal(["{{table:case-returns}}"], body.UnresolvedCodes);
        AssertWarning("{{table:case-returns}}");
    }

    [Fact]
    public async Task A_throwing_resolver_never_fails_the_page()
    {
        var throwing = new FakeShortCodeResolver("price", _ => throw new InvalidOperationException("database down"));
        var builder = CreateBuilder(throwing);

        var body = await builder.BuildAsync("The price is {{price:ak-47-redline}} today.", Context, CancellationToken.None);

        var html = Html(Assert.IsType<HtmlContentSegment>(Assert.Single(body.Segments)));
        Assert.StartsWith("<p>The price is ", html, StringComparison.Ordinal);
        Assert.Contains(MissingValueMark, html, StringComparison.Ordinal);
        Assert.Equal(["{{price:ak-47-redline}}"], body.UnresolvedCodes);
        Assert.Contains(logger.Entries, entry => entry.Level == LogLevel.Warning && entry.Exception is InvalidOperationException);
        AssertWarning("{{price:ak-47-redline}}");
        AssertNoTokenCharacters(body);
    }

    [Fact]
    public async Task A_null_result_shows_the_missing_value()
    {
        var builder = CreateBuilder(new FakeShortCodeResolver("price", _ => null));

        var body = await builder.BuildAsync("Price {{price:ak-47-redline}}.", Context, CancellationToken.None);

        Assert.Contains(MissingValueMark, Html(Assert.IsType<HtmlContentSegment>(Assert.Single(body.Segments))), StringComparison.Ordinal);
        Assert.Equal(["{{price:ak-47-redline}}"], body.UnresolvedCodes);
    }

    [Fact]
    public async Task Two_codes_in_one_paragraph_are_both_replaced_in_order()
    {
        var keyResolver = new FakeShortCodeResolver("key-price", _ => Inline("$2.49"));
        var builder = CreateBuilder(Price("$31.20"), keyResolver);

        var body = await builder.BuildAsync("Skin {{price:ak-47-redline}}, key {{key-price}}.", Context, CancellationToken.None);

        Assert.Equal(
            "<p>Skin <data value=\"31.20\">$31.20</data>, key <data value=\"2.49\">$2.49</data>.</p>",
            Html(Assert.IsType<HtmlContentSegment>(Assert.Single(body.Segments))));
        Assert.Empty(body.UnresolvedCodes);
    }

    [Fact]
    public async Task A_body_without_codes_is_the_rendered_markdown()
    {
        var resolver = Price("$31.20");
        var builder = CreateBuilder(resolver);

        var body = await builder.BuildAsync("## Why prices move\n\nOne paragraph here.\n\n- a list", Context, CancellationToken.None);

        Assert.Equal(3, body.Segments.Count);
        Assert.Equal([false, true, false], body.Segments.Cast<HtmlContentSegment>().Select(segment => segment.IsParagraph));
        Assert.Equal("Why prices move", Assert.Single(body.Headings).Text);
        Assert.Equal(new MarkdownRenderer(Options.Create(new ContentOptions())).Render("## Why prices move\n\nOne paragraph here.\n\n- a list").WordCount, body.WordCount);
        Assert.Empty(body.UnresolvedCodes);
        Assert.Empty(resolver.Resolved);
        Assert.Empty(logger.Entries);
    }

    [Fact]
    public async Task The_first_resolver_that_can_resolve_a_code_is_used()
    {
        var first = Price("$1.00");
        var second = Price("$2.00");
        var builder = CreateBuilder(first, second);

        await builder.BuildAsync("{{price:ak-47-redline}} inline", Context, CancellationToken.None);

        Assert.Single(first.Resolved);
        Assert.Empty(second.Resolved);
    }

    [Fact]
    public async Task A_block_result_for_an_inline_code_shows_the_missing_value()
    {
        var builder = CreateBuilder(new FakeShortCodeResolver("chart", _ => new BlockShortCodeResult(ChartPartialPath, new object())));

        var body = await builder.BuildAsync("See {{chart:item:ak-47-redline:all}} here.", Context, CancellationToken.None);

        Assert.Contains(MissingValueMark, Html(Assert.IsType<HtmlContentSegment>(Assert.Single(body.Segments))), StringComparison.Ordinal);
        Assert.Equal(["{{chart:item:ak-47-redline:all}}"], body.UnresolvedCodes);
        AssertNoTokenCharacters(body);
    }

    [Fact]
    public async Task An_inline_result_for_a_code_alone_on_its_line_stays_in_its_paragraph()
    {
        var builder = CreateBuilder(new FakeShortCodeResolver("as-of", _ => Inline("16 Dec 2026")));

        var body = await builder.BuildAsync("{{as-of}}", Context, CancellationToken.None);

        var segment = Assert.IsType<HtmlContentSegment>(Assert.Single(body.Segments));
        Assert.Equal("<p><data value=\"16 Dec 2026\">16 Dec 2026</data></p>", Html(segment));
    }

    [Fact]
    public async Task A_code_in_a_heading_is_resolved_in_the_heading_list()
    {
        var builder = CreateBuilder(Price("$31.20"));

        var body = await builder.BuildAsync("## Worth {{price:ak-47-redline}} now\n\n## Missing {{key-price}}", Context, CancellationToken.None);

        Assert.Equal(["Worth $31.20 now", "Missing " + MissingValueMark], body.Headings.Select(heading => heading.Text));
        AssertNoTokenCharacters(body);
    }

    [Fact]
    public async Task Cancellation_is_not_swallowed()
    {
        using var cancellation = new CancellationTokenSource();
        var builder = CreateBuilder(new FakeShortCodeResolver("price", _ =>
        {
            cancellation.Cancel();
            throw new OperationCanceledException(cancellation.Token);
        }));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => builder.BuildAsync("Price {{price:ak-47-redline}}.", Context, cancellation.Token));
    }

    private ContentBodyBuilder CreateBuilder(params IShortCodeResolver[] resolvers) =>
        new(new MarkdownRenderer(Options.Create(new ContentOptions())), resolvers, DisplayFormatterFactory.Create(), logger);

    private static FakeShortCodeResolver Price(string text) => new("price", _ => Inline(text));

    private static InlineShortCodeResult Inline(string text) =>
        new(new HtmlString("<data value=\"" + text.TrimStart('$') + "\">" + text + "</data>"));

    private static string Html(HtmlContentSegment segment)
    {
        using var writer = new StringWriter();
        segment.Html.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }

    private static void AssertNoTokenCharacters(ContentBody body)
    {
        foreach (var segment in body.Segments.OfType<HtmlContentSegment>())
        {
            Assert.DoesNotContain(ShortCodeScanner.TokenStart, Html(segment));
            Assert.DoesNotContain(ShortCodeScanner.TokenEnd, Html(segment));
        }

        foreach (var heading in body.Headings)
        {
            Assert.DoesNotContain(ShortCodeScanner.TokenStart, heading.Text + heading.Identifier);
            Assert.DoesNotContain(ShortCodeScanner.TokenEnd, heading.Text + heading.Identifier);
        }
    }

    private void AssertWarning(string codeText)
    {
        Assert.Contains(
            logger.Entries,
            entry => entry.Level == LogLevel.Warning
                && entry.Message.Contains(codeText, StringComparison.Ordinal)
                && entry.Message.Contains(Context.UrlPath, StringComparison.Ordinal));
    }
}
