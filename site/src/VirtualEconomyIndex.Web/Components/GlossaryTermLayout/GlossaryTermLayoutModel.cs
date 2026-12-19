using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Components.GlossaryTermLayout;

/// <summary>
/// The data of a glossary term page (design document section 4.8). A page puts an instance under
/// <see cref="ViewDataKey"/> in its view data before it uses <c>_GlossaryTermLayout</c>.
/// </summary>
public sealed record GlossaryTermLayoutModel(
    string Term,
    IReadOnlyList<BreadcrumbItem> Breadcrumb,
    IHtmlContent Definition,
    IReadOnlyList<GlossaryLink> RelatedTerms,
    IReadOnlyList<GlossaryLink> SeeAlso)
{
    /// <summary>The view data key the layout reads the model from.</summary>
    public const string ViewDataKey = "GlossaryTermLayout";
}
