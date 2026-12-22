using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Pages.Items.Provenance;

/// <summary>The encoded table cells of the provenance sections.</summary>
internal static class ProvenanceCells
{
    public static IHtmlContent Text(string text) => new HtmlContentBuilder().Append(text);

    /// <summary>A link, or only the text when there is no page to link to.</summary>
    public static IHtmlContent Link(string text, string? path) => path is null
        ? Text(text)
        : new HtmlContentBuilder().AppendHtml("<a href=\"").Append(path).AppendHtml("\">").Append(text).AppendHtml("</a>");
}
