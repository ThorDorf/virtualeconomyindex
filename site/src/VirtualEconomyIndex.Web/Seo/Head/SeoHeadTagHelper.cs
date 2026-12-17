using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Seo.Metadata;

namespace VirtualEconomyIndex.Web.Seo.Head;

/// <summary>
/// <c>&lt;seo-head /&gt;</c>: writes the document head from <see cref="PageMetadata"/> by calling every
/// <see cref="ISeoHeadContributor"/> in ascending order. A page that is not a <see cref="PublicPageModel"/> (error,
/// account and style guide pages) takes its title and robots directive from view data.
/// </summary>
[HtmlTargetElement("seo-head", TagStructure = TagStructure.WithoutEndTag)]
public sealed class SeoHeadTagHelper : TagHelper
{
    // Equal to the constants of LayoutViewDataKeys (DES-008), which this task does not reference.
    private const string TitleViewDataKey = "Title";
    private const string RobotsDirectiveViewDataKey = "RobotsDirective";

    private readonly IEnumerable<ISeoHeadContributor> contributors;
    private readonly IOptions<SeoOptions> options;

    public SeoHeadTagHelper(IEnumerable<ISeoHeadContributor> contributors, IOptions<SeoOptions> options)
    {
        this.contributors = contributors;
        this.options = options;
    }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(output);

        var metadata = ResolveMetadata();
        output.TagName = null;
        output.TagMode = TagMode.StartTagAndEndTag;

        var content = new HtmlContentBuilder();
        foreach (var contributor in contributors.OrderBy(contributor => contributor.Order))
        {
            contributor.Contribute(metadata, ViewContext.HttpContext, content);
        }

        output.Content.SetHtmlContent(content);
    }

    private PageMetadata ResolveMetadata()
    {
        if (ViewContext.ViewData.Model is PublicPageModel publicPageModel)
        {
            return publicPageModel.Metadata;
        }

        var title = ViewContext.ViewData[TitleViewDataKey] as string;
        var robotsDirective = ViewContext.ViewData[RobotsDirectiveViewDataKey] as string;
        return new PageMetadata
        {
            Title = string.IsNullOrEmpty(title) ? options.Value.SiteName : title,
            RobotsDirectiveOverride = string.IsNullOrEmpty(robotsDirective)
                ? RobotsDirectiveResolver.NoIndexNoFollowDirective
                : robotsDirective,
        };
    }
}
