namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>
/// The model of <c>_PageSections.cshtml</c>: the sections whose order is at least <paramref name="FromOrder"/> and below
/// <paramref name="ToOrder"/> are rendered, in list order.
/// </summary>
public sealed record PageSectionRange(IReadOnlyList<RenderedPageSection> Sections, int FromOrder, int ToOrder)
{
    /// <summary>The sections inside the range.</summary>
    public IEnumerable<RenderedPageSection> SectionsInRange =>
        Sections.Where(section => section.Order >= FromOrder && section.Order < ToOrder);
}
