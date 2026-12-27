using System.Text;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.Tables;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Features.Content.Markdown;

/// <summary>
/// Markdig pipeline with pipe tables, automatic heading identifiers and raw HTML disabled, so any <c>&lt;</c> typed in
/// a file is shown as text. The pipeline is immutable and shared; every call renders with its own renderer.
/// </summary>
public sealed class MarkdownRenderer(IOptions<ContentOptions> options) : IMarkdownRenderer
{
    private const int HeadingLevelListed = 2;

    private static readonly string[] SafeLinkSchemes = ["http", "https", "mailto"];

    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder()
        .UsePipeTables()
        .UseAutoIdentifiers(AutoIdentifierOptions.Default)
        .DisableHtml()
        .Build();

    public MarkdownRendering Render(string markdown)
    {
        ArgumentNullException.ThrowIfNull(markdown);

        var document = Markdig.Markdown.Parse(markdown, Pipeline);
        foreach (var automaticLink in document.Descendants<AutolinkInline>().Where(candidate => !candidate.IsEmail).ToList())
        {
            // An angle-bracket autolink renders without attributes, so it becomes an ordinary link that can carry rel.
            var link = new LinkInline(automaticLink.Url, string.Empty);
            link.AppendChild(new LiteralInline(automaticLink.Url));
            automaticLink.ReplaceBy(link);
        }

        foreach (var link in document.Descendants<LinkInline>().ToList())
        {
            if (!link.IsImage && options.Value.IsUnpublished(link.Url))
            {
                link.ReplaceBy(new ContainerInline());
                continue;
            }

            AdjustLink(link);
        }

        foreach (var table in document.Descendants<Table>())
        {
            AlignWithClasses(table);
            NameCells(table);
        }

        var blocks = new List<MarkdownBlock>();
        var headings = new List<ContentHeading>();
        var wordCount = 0;
        foreach (var block in document)
        {
            blocks.Add(new MarkdownBlock(RenderBlock(block), KindOf(block)));
            wordCount += CountWords(block);
            foreach (var heading in block is HeadingBlock own ? [own] : block.Descendants<HeadingBlock>())
            {
                var identifier = heading.TryGetAttributes()?.Id;
                if (heading.Level == HeadingLevelListed && !string.IsNullOrEmpty(identifier))
                {
                    headings.Add(new ContentHeading(PlainText(heading), identifier, heading.Level));
                }
            }
        }

        return new MarkdownRendering(blocks, headings, wordCount);
    }

    private static MarkdownBlockKind KindOf(Block block) => block switch
    {
        ParagraphBlock => MarkdownBlockKind.Paragraph,
        HeadingBlock => MarkdownBlockKind.Heading,
        _ => MarkdownBlockKind.Other,
    };

    private static string RenderBlock(Block block)
    {
        using var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        renderer.Render(block);
        writer.Flush();
        return writer.ToString().Trim();
    }

    /// <summary>
    /// Markdig writes the alignment of a column as an inline style, which the content security policy blocks. The cells carry
    /// a class instead.
    /// </summary>
    private static void AlignWithClasses(Table table)
    {
        foreach (var row in table.OfType<TableRow>())
        {
            for (var index = 0; index < Math.Min(row.Count, table.ColumnDefinitions.Count); index++)
            {
                switch (table.ColumnDefinitions[index].Alignment)
                {
                    case TableColumnAlign.Right:
                        row[index].GetAttributes().AddClass("align-end");
                        break;
                    case TableColumnAlign.Center:
                        row[index].GetAttributes().AddClass("align-center");
                        break;
                }
            }
        }

        foreach (var column in table.ColumnDefinitions)
        {
            column.Alignment = null;
        }
    }

    /// <summary>Every cell carries the name of its column, which a phone writes in front of it when the row does not fit side by side.</summary>
    private static void NameCells(Table table)
    {
        var rows = table.OfType<TableRow>().ToList();
        if (rows.FirstOrDefault(row => row.IsHeader) is not { } header)
        {
            return;
        }

        var names = header.Select(cell => string.Concat(cell.Descendants<LeafBlock>().Select(PlainText))).ToList();
        foreach (var row in rows.Where(row => !row.IsHeader))
        {
            for (var index = 0; index < Math.Min(row.Count, names.Count); index++)
            {
                row[index].GetAttributes().AddPropertyIfNotExist("data-column", names[index]);
            }
        }
    }

    /// <summary>External links get <c>rel="noopener"</c>; a link with a scheme that can run script is replaced by a fragment link.</summary>
    private static void AdjustLink(LinkInline link)
    {
        var url = link.Url;
        if (string.IsNullOrEmpty(url))
        {
            return;
        }

        if (link.IsImage)
        {
            link.GetAttributes().AddPropertyIfNotExist("loading", "lazy");
        }

        if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
        {
            if (!link.IsImage)
            {
                link.GetAttributes().AddPropertyIfNotExist("rel", "noopener");
            }

            return;
        }

        var colon = url.IndexOf(':', StringComparison.Ordinal);
        var firstSeparator = url.IndexOfAny(['/', '?', '#']);
        var hasScheme = colon > 0 && (firstSeparator < 0 || colon < firstSeparator);
        if (hasScheme && !SafeLinkSchemes.Contains(url[..colon], StringComparer.OrdinalIgnoreCase))
        {
            link.Url = "#";
        }
    }

    private static string PlainText(LeafBlock block)
    {
        var builder = new StringBuilder();
        AppendText(block, builder);
        return builder.ToString().Trim();
    }

    private static void AppendText(LeafBlock block, StringBuilder builder)
    {
        if (block.Inline is null)
        {
            return;
        }

        foreach (var inline in block.Inline.Descendants())
        {
            switch (inline)
            {
                case LiteralInline literal:
                    builder.Append(literal.Content.ToString());
                    break;
                case CodeInline code:
                    builder.Append(code.Content);
                    break;
                case LineBreakInline:
                    builder.Append(' ');
                    break;
            }
        }
    }

    private static int CountWords(Block block)
    {
        var count = 0;
        var leaves = block is LeafBlock leaf ? [leaf] : block.Descendants<LeafBlock>().ToList();
        foreach (var item in leaves)
        {
            var builder = new StringBuilder();
            AppendText(item, builder);
            count += builder.ToString().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        }

        return count;
    }
}
