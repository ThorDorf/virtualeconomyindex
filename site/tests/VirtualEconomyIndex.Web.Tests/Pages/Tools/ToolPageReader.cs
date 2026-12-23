using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

/// <summary>Reads a rendered tool page.</summary>
internal static partial class ToolPageReader
{
    /// <summary>The large value, or null while the page shows an error.</summary>
    public static string? Answer(this IHtmlDocument document) => document.QuerySelector(".tool__value")?.TextContent;

    /// <summary>The text of the whole answer, with every run of white space as one space.</summary>
    public static string AnswerText(this IHtmlDocument document) => Collapse(document.QuerySelector("#tool-answer")!.TextContent);

    /// <summary>The numbers behind the answer.</summary>
    public static IReadOnlyList<string> Facts(this IHtmlDocument document) =>
        [.. document.QuerySelectorAll(".tool__facts dd").Select(fact => fact.TextContent)];

    /// <summary>Label and value of every line with a bar.</summary>
    public static IReadOnlyList<(string Label, string Value)> Lines(this IParentNode node) =>
        [.. node.QuerySelectorAll(".tool-rows__line").Select(line => (
            Collapse(line.QuerySelector(".tool-rows__label")!.TextContent),
            Collapse(line.QuerySelector(".tool-rows__value")!.TextContent)))];

    /// <summary>The names of the fields that are marked as wrong.</summary>
    public static IReadOnlyList<string?> InvalidFields(this IHtmlDocument document) => document
        .QuerySelectorAll("main [aria-invalid='true']").Select(field => field.GetAttribute("name")).ToList();

    public static string FieldValue(this IHtmlDocument document, string name) =>
        document.QuerySelector($"main [name='{name}']")!.GetAttribute("value") ?? string.Empty;

    public static string Collapse(string text) => WhiteSpace().Replace(text, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();
}
