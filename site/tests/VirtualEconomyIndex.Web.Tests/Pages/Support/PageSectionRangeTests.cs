using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

public sealed class PageSectionRangeTests
{
    private static readonly RenderedPageSection[] Sections =
    [
        new(100, "~/a.cshtml", "a"),
        new(200, "~/b.cshtml", "b"),
        new(499, "~/c.cshtml", "c"),
        new(500, "~/d.cshtml", "d"),
    ];

    [Fact]
    public void The_range_includes_its_lower_bound_and_excludes_its_upper_bound()
    {
        var range = new PageSectionRange(Sections, 200, 500);

        Assert.Equal(["b", "c"], range.SectionsInRange.Select(section => section.Model));
    }

    [Fact]
    public void An_empty_range_has_no_section()
    {
        Assert.Empty(new PageSectionRange(Sections, 300, 300).SectionsInRange);
    }
}
