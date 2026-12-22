using System.Text.RegularExpressions;
using AngleSharp.Html.Dom;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

/// <summary>Reads the results of a rendered tool page.</summary>
internal static partial class ToolPageReader
{
    /// <summary>The text of the results, with every run of white space as one space.</summary>
    public static string Results(this IHtmlDocument document) => Collapse(document.QuerySelector("output")!.TextContent);

    /// <summary>The cells of the results row whose first cell starts with <paramref name="label"/>, without that cell.</summary>
    public static IReadOnlyList<string> ResultRow(this IHtmlDocument document, string label) => document
        .QuerySelectorAll("output tbody tr, output tfoot tr")
        .Single(row => Collapse(row.Children[0].TextContent).StartsWith(label, StringComparison.Ordinal))
        .Children.Skip(1).Select(cell => Collapse(cell.TextContent)).ToList();

    /// <summary>The names of the fields that are marked as wrong.</summary>
    public static IReadOnlyList<string?> InvalidFields(this IHtmlDocument document) => document
        .QuerySelectorAll("main [aria-invalid='true']").Select(field => field.GetAttribute("name")).ToList();

    public static string FieldValue(this IHtmlDocument document, string name) =>
        document.QuerySelector($"main [name='{name}']")!.GetAttribute("value") ?? string.Empty;

    public static string Collapse(string text) => WhiteSpace().Replace(text, " ").Trim();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhiteSpace();
}
