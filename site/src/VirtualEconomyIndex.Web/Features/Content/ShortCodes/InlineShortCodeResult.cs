using Microsoft.AspNetCore.Html;

namespace VirtualEconomyIndex.Web.Features.Content.ShortCodes;

/// <summary>HTML placed where the code stood inside a sentence, a list item or a table cell.</summary>
public sealed record InlineShortCodeResult(IHtmlContent Html) : ShortCodeResult;
