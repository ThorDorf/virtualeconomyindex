using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Components.ArticleLayout;

/// <summary>
/// The data of an article page (design document section 4.8). A page puts an instance under <see cref="ViewDataKey"/> in its
/// view data before it uses <c>_ArticleLayout</c>. <see cref="AuthorPortraitUrl"/> and <see cref="UpdatedOn"/> may be
/// <c>null</c>; an empty list omits its section. With a <see cref="Stage"/> the page opens with it instead of a plain heading.
/// </summary>
public sealed record ArticleLayoutModel(
    string Title,
    IReadOnlyList<BreadcrumbItem> Breadcrumb,
    string AuthorName,
    string AuthorSlug,
    string? AuthorPortraitUrl,
    string AuthorRole,
    string AuthorBiography,
    DateTimeOffset PublishedOn,
    DateTimeOffset? UpdatedOn,
    IReadOnlyList<string> Takeaways,
    IReadOnlyList<ArticleHeading> Headings,
    IReadOnlyList<ArticleLink> Sources,
    IReadOnlyList<ArticleLink> Related,
    StageContent? Stage = null)
{
    /// <summary>The view data key the layout reads the model from.</summary>
    public const string ViewDataKey = "ArticleLayout";

    /// <summary>The path of the author page.</summary>
    public string AuthorUrl => "/authors/" + AuthorSlug + "/";

    /// <summary>The takeaways as the list the callout prints; every text is HTML-encoded.</summary>
    public IHtmlContent TakeawaysBody()
    {
        var builder = new HtmlContentBuilder().AppendHtml("<ul>");
        foreach (var takeaway in Takeaways)
        {
            builder.AppendHtml("<li>").Append(takeaway).AppendHtml("</li>");
        }

        return builder.AppendHtml("</ul>");
    }
}
