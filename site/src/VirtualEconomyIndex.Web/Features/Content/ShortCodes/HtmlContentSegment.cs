using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>One top-level Markdown block with its inline codes resolved; <see cref="IsParagraph"/> lets a page place a slot between paragraphs.</summary>
public sealed record HtmlContentSegment(IHtmlContent Html, bool IsParagraph) : ContentSegment;
