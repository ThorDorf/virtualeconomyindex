using System.Net;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.Markdown;

namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>
/// Replaces the codes of a body with tokens, renders the Markdown, resolves each code with the first resolver that can,
/// and merges the results: an inline result replaces its token inside the block HTML, a block result of a code that
/// is the only content of its block becomes a <see cref="PartialContentSegment"/>. A code that cannot be resolved
/// (no resolver, a <c>null</c> result, an exception, or a block result where only inline HTML fits) never fails the
/// page: the sentence of an inline code is left out (<see cref="MissingValueSentences"/>), a table cell or heading shows the missing
/// value, a block code shows nothing, and the code is listed in
/// <see cref="ContentBody.UnresolvedCodes"/> and logged as a warning with the URL path.
/// </summary>
public sealed partial class ContentBodyBuilder(
    IMarkdownRenderer markdownRenderer,
    IEnumerable<IShortCodeResolver> resolvers,
    IDisplayFormatter displayFormatter,
    ILogger<ContentBodyBuilder> logger) : IContentBodyBuilder
{
    private const string ParagraphStart = "<p>";
    private const string ParagraphEnd = "</p>";
    private const string HeadingMissingValueText = "\u2014";

    private readonly IReadOnlyList<IShortCodeResolver> orderedResolvers = resolvers.ToList();

    public async Task<ContentBody> BuildAsync(string bodyMarkdown, ShortCodeContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(bodyMarkdown);
        ArgumentNullException.ThrowIfNull(context);

        PageCurrency.UseGameOfText(context.GameSlug);
        var invocations = ShortCodeScanner.Scan(bodyMarkdown);
        var results = new ShortCodeResult?[invocations.Count];
        for (var index = 0; index < invocations.Count; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            results[index] = await ResolveAsync(invocations[index], context, cancellationToken).ConfigureAwait(false);
        }

        var missingIndexes = Enumerable.Range(0, invocations.Count)
            .Where(index => !invocations[index].IsBlock && results[index] is not InlineShortCodeResult)
            .ToHashSet();
        var rendering = markdownRenderer.Render(MissingValueSentences.Remove(ShortCodeScanner.ReplaceWithTokens(bodyMarkdown), missingIndexes.Contains));

        var missingValueHtml = ToHtmlString(displayFormatter.MissingValueHtml());
        var unresolvedIndexes = new SortedSet<int>(Enumerable.Range(0, invocations.Count).Where(index => results[index] is null || missingIndexes.Contains(index)));

        var segments = new List<ContentSegment>();
        foreach (var block in rendering.Blocks)
        {
            if (TryGetSingleBlockToken(block, invocations.Count, out var blockIndex))
            {
                switch (results[blockIndex])
                {
                    case BlockShortCodeResult blockResult:
                        segments.Add(new PartialContentSegment(blockResult.PartialPath, blockResult.Model));
                        continue;
                    case null when invocations[blockIndex].IsBlock:
                        continue;
                }
            }

            var html = ShortCodeScanner.ReplaceTokens(block.Html, index => InlineHtml(index, invocations, results, unresolvedIndexes, missingValueHtml));
            segments.Add(new HtmlContentSegment(new HtmlString(ShortCodeScanner.RemoveTokenCharacters(html)), block.Kind == MarkdownBlockKind.Paragraph));
        }

        var headings = rendering.Headings
            .Select(heading => heading with { Text = HeadingText(heading.Text, invocations, results) })
            .ToList();

        var unresolvedCodes = new List<string>();
        foreach (var index in unresolvedIndexes)
        {
            var codeText = invocations[index].ToCodeText();
            unresolvedCodes.Add(codeText);
            LogUnresolved(logger, codeText, context.UrlPath);
        }

        return new ContentBody(segments, headings, rendering.WordCount, unresolvedCodes) { GameSlug = context.GameSlug };
    }

    private async ValueTask<ShortCodeResult?> ResolveAsync(ShortCodeInvocation invocation, ShortCodeContext context, CancellationToken cancellationToken)
    {
        try
        {
            var resolver = orderedResolvers.FirstOrDefault(candidate => candidate.CanResolve(invocation));
            if (resolver is null)
            {
                return null;
            }

            return await resolver.ResolveAsync(invocation, context, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            LogResolverFailed(logger, exception, invocation.ToCodeText(), context.UrlPath);
            return null;
        }
    }

    /// <summary>True when the block is a paragraph that holds nothing but one token.</summary>
    private static bool TryGetSingleBlockToken(MarkdownBlock block, int invocationCount, out int index)
    {
        index = -1;
        var html = block.Html;
        if (block.Kind != MarkdownBlockKind.Paragraph
            || !html.StartsWith(ParagraphStart, StringComparison.Ordinal)
            || !html.EndsWith(ParagraphEnd, StringComparison.Ordinal))
        {
            return false;
        }

        var inner = html[ParagraphStart.Length..^ParagraphEnd.Length];
        return ShortCodeScanner.TryParseSingleToken(inner, out index) && index < invocationCount;
    }

    /// <summary>
    /// The HTML that replaces a token inside a block. A block code in a block with other text cannot become a partial,
    /// so a block result there counts as unresolved.
    /// </summary>
    private static string InlineHtml(int index, IReadOnlyList<ShortCodeInvocation> invocations, ShortCodeResult?[] results, SortedSet<int> unresolvedIndexes, string missingValueHtml)
    {
        if (index >= invocations.Count)
        {
            return string.Empty;
        }

        if (results[index] is InlineShortCodeResult inlineResult)
        {
            return ToHtmlString(inlineResult.Html);
        }

        unresolvedIndexes.Add(index);
        return invocations[index].IsBlock ? string.Empty : missingValueHtml;
    }

    /// <summary>The heading text with each token replaced by the plain text of its inline result, or the em dash.</summary>
    private static string HeadingText(string text, IReadOnlyList<ShortCodeInvocation> invocations, ShortCodeResult?[] results)
    {
        var replaced = ShortCodeScanner.ReplaceTokens(
            text,
            index => index < invocations.Count && results[index] is InlineShortCodeResult inlineResult
                ? WebUtility.HtmlDecode(TagPattern().Replace(ToHtmlString(inlineResult.Html), string.Empty))
                : HeadingMissingValueText);
        return ShortCodeScanner.RemoveTokenCharacters(replaced).Trim();
    }

    private static string ToHtmlString(IHtmlContent content)
    {
        using var writer = new StringWriter();
        content.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }

    [GeneratedRegex("<[^>]*>", RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();

    [LoggerMessage(Level = LogLevel.Warning, Message = "The short code {ShortCode} on {UrlPath} could not be resolved; its sentence is left out.")]
    private static partial void LogUnresolved(ILogger logger, string shortCode, string urlPath);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The resolver of the short code {ShortCode} on {UrlPath} failed.")]
    private static partial void LogResolverFailed(ILogger logger, Exception exception, string shortCode, string urlPath);
}
