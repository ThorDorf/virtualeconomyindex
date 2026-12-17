using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VirtualEconomyIndex.Web.Components.Layout;

/// <summary>
/// Writes the page-specific part of the document head (title, robots directive and, later, metadata, canonical link and
/// structured data) into the shared layout, after the style sheet and icon links and before the <c>Head</c> section.
/// The search workstream replaces it with <c>services.Replace(…)</c>.
/// </summary>
public interface IPageHeadRenderer
{
    ValueTask<IHtmlContent> RenderAsync(ViewContext viewContext, CancellationToken cancellationToken);
}
