using System.Net;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary>
/// Splits the body of a glossary file at the level 2 headings of the glossary template (<c>content/README.md</c> section 3:
/// definition, explanation, example, related terms; task WEB-042 step 2). The segments before <c>Example</c> are the page
/// body; the segments under <c>Example</c> fill the layout's <c>Example</c> section, except a block short code, which fills
/// <c>LiveExample</c>; the <c>Related terms</c> part is dropped, because the layout renders the related terms from the front
/// matter. The opening paragraph is dropped when it repeats the short definition, which the layout already shows.
/// </summary>
public static partial class GlossaryBodySplitter
{
    /// <summary>The heading of the template that starts the example.</summary>
    public const string ExampleHeading = "Example";

    /// <summary>The heading of the template that starts the related terms.</summary>
    public const string RelatedTermsHeading = "Related terms";

    public static GlossaryBodyParts Split(ContentBody body, string? shortDefinition)
    {
        ArgumentNullException.ThrowIfNull(body);

        var explanation = new List<ContentSegment>();
        var example = new List<ContentSegment>();
        var liveExample = new List<ContentSegment>();
        var part = Part.Explanation;

        foreach (var segment in body.Segments)
        {
            var heading = LevelTwoHeadingText(segment);
            if (heading is not null)
            {
                if (string.Equals(heading, ExampleHeading, StringComparison.OrdinalIgnoreCase))
                {
                    part = Part.Example;
                    continue;
                }

                if (string.Equals(heading, RelatedTermsHeading, StringComparison.OrdinalIgnoreCase))
                {
                    part = Part.RelatedTerms;
                    continue;
                }
            }

            switch (part)
            {
                case Part.Explanation:
                    if (explanation.Count == 0 && RepeatsDefinition(segment, shortDefinition))
                    {
                        continue;
                    }

                    explanation.Add(segment);
                    break;
                case Part.Example when segment is PartialContentSegment:
                    liveExample.Add(segment);
                    break;
                case Part.Example:
                    example.Add(segment);
                    break;
            }
        }

        return new GlossaryBodyParts(
            body with { Segments = explanation },
            body with { Segments = example },
            liveExample.Count == 0 ? null : body with { Segments = liveExample });
    }

    /// <summary>The plain text of a level 2 heading segment, or <c>null</c> for any other segment.</summary>
    private static string? LevelTwoHeadingText(ContentSegment segment)
    {
        if (segment is not HtmlContentSegment { IsParagraph: false } htmlSegment)
        {
            return null;
        }

        var match = LevelTwoHeadingPattern().Match(ToHtmlString(htmlSegment.Html));
        return match.Success ? PlainText(match.Groups["text"].Value) : null;
    }

    private static bool RepeatsDefinition(ContentSegment segment, string? shortDefinition)
    {
        if (string.IsNullOrWhiteSpace(shortDefinition) || segment is not HtmlContentSegment { IsParagraph: true } htmlSegment)
        {
            return false;
        }

        return string.Equals(PlainText(ToHtmlString(htmlSegment.Html)), shortDefinition.Trim(), StringComparison.Ordinal);
    }

    private static string ToHtmlString(IHtmlContent content)
    {
        using var writer = new StringWriter();
        content.WriteTo(writer, HtmlEncoder.Default);
        return writer.ToString();
    }

    private static string PlainText(string html) =>
        WebUtility.HtmlDecode(TagPattern().Replace(html, string.Empty)).Trim();

    [GeneratedRegex(@"^\s*<h2\b[^>]*>(?<text>.*?)</h2>\s*$", RegexOptions.CultureInvariant | RegexOptions.Singleline)]
    private static partial Regex LevelTwoHeadingPattern();

    [GeneratedRegex("<[^>]*>", RegexOptions.CultureInvariant)]
    private static partial Regex TagPattern();

    private enum Part
    {
        Explanation,
        Example,
        RelatedTerms,
    }
}
