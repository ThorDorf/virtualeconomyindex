using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using VirtualEconomyIndex.Web.Components.Layout;

namespace VirtualEconomyIndex.Web.Components.TagHelpers;

/// <summary>
/// <c>&lt;body-end-partials /&gt;</c>: renders every compiled view whose path starts with
/// <c>/Pages/Shared/BodyEnd/_</c>, in ordinal path order, so a feature adds a partial at the end of the body (a dialog,
/// a drawer) without editing the layout (decision REPO-3).
/// </summary>
[HtmlTargetElement("body-end-partials", TagStructure = TagStructure.WithoutEndTag)]
public sealed class BodyEndPartialsTagHelper : TagHelper
{
    private readonly BodyEndPartialCatalogue catalogue;
    private readonly IHtmlHelper htmlHelper;

    public BodyEndPartialsTagHelper(BodyEndPartialCatalogue catalogue, IHtmlHelper htmlHelper)
    {
        this.catalogue = catalogue;
        this.htmlHelper = htmlHelper;
    }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override async Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(output);

        output.TagName = null;
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Content.Clear();

        if (catalogue.ViewPaths.Count == 0)
        {
            return;
        }

        ((IViewContextAware)htmlHelper).Contextualize(ViewContext);
        foreach (var viewPath in catalogue.ViewPaths)
        {
            output.Content.AppendHtml(await htmlHelper.PartialAsync(viewPath));
        }
    }
}
