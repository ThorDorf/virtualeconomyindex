using VirtualEconomyIndex.Web.Components.Breadcrumb;

namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>The model of a section that can open the page it stands on: it then carries the first heading and the way to the page, and the page prints no opening of its own.</summary>
public interface IPageOpening
{
    /// <summary>The same section as the opening of the page with this name.</summary>
    /// <param name="pageName">The name of the page.</param>
    /// <param name="trail">The way to the page.</param>
    /// <param name="updatedAtUtc">The time of the newest price on the page, or null.</param>
    IPageOpening OpenPage(string pageName, IReadOnlyList<BreadcrumbItem> trail, DateTime? updatedAtUtc);
}
