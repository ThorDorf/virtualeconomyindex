using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.DataTable;

/// <summary>Markup of every DataTable case in the style guide entry (convention C6 of the DES task file).</summary>
public sealed class DataTableMarkupTests : IDisposable
{
    private readonly StyleGuideApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    public static TheoryData<string> AllCases { get; } = new()
    {
        "data-table--default", "data-table--sorted-descending", "data-table--compact", "data-table--with-filter",
        "data-table--with-pagination", "data-table--all-columns", "data-table--empty", "data-table--stale-row",
        "data-table--with-footer", "data-table--long-content", "data-table--hidden-caption", "data-table--hover",
        "data-table--focus",
    };

    [Theory]
    [MemberData(nameof(AllCases))]
    public async Task Every_case_is_a_real_table_with_caption_scoped_headers_and_a_named_focusable_scroll_region(string caseName)
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var stage = document.Case(caseName);
        var region = stage.QuerySelector(".data-table__scroll")!;
        var table = region.QuerySelector("table.data-table")!;
        var caption = table.QuerySelector(":scope > caption")!;

        Assert.Equal("0", region.GetAttribute("tabindex"));
        Assert.Equal("region", region.GetAttribute("role"));
        Assert.Equal(caption.Id, region.GetAttribute("aria-labelledby"));
        Assert.Equal("AK-47 skins by price", caption.TextContent);
        Assert.All(table.QuerySelectorAll("thead th"), header => Assert.Equal("col", header.GetAttribute("scope")));
        Assert.All(table.QuerySelectorAll("tbody th, tfoot th"), header => Assert.Equal("row", header.GetAttribute("scope")));
        Assert.Empty(stage.QuerySelectorAll("script"));
    }

    [Fact]
    public async Task Caption_identifiers_are_unique_on_the_page()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var identifiers = document.Document.QuerySelectorAll("caption.data-table__caption").Select(caption => caption.Id).ToArray();

        Assert.Equal(identifiers.Length, identifiers.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task Every_sortable_header_has_aria_sort_and_a_toggle_link_and_only_the_active_one_has_the_arrow()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var headers = document.Case("data-table--sorted-descending").QuerySelectorAll("thead th");

        Assert.Equal("none", headers[0].GetAttribute("aria-sort"));
        Assert.EndsWith("?sort=name&direction=ascending", headers[0].QuerySelector("a")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Null(headers[0].QuerySelector("svg.icon"));
        Assert.Equal("descending", headers[1].GetAttribute("aria-sort"));
        Assert.EndsWith("?sort=price&direction=ascending", headers[1].QuerySelector("a")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.NotNull(headers[1].QuerySelector("svg.icon"));
        Assert.Null(headers[2].GetAttribute("aria-sort"));
        Assert.Null(headers[2].QuerySelector("a"));
    }

    [Fact]
    public async Task Numeric_columns_are_marked_and_the_first_cell_of_a_row_is_a_row_header()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var row = document.Case("data-table--default").QuerySelector("tbody tr")!;

        Assert.Equal("TH", row.Children[0].TagName);
        Assert.Contains("data-table__numeric", row.Children[1].ClassList);
        Assert.Contains("numeric", row.Children[1].ClassList);
        Assert.Contains("data-table__priority-2", row.Children[3].ClassList);
        Assert.Contains("data-table__priority-3", row.Children[4].ClassList);
    }

    [Fact]
    public async Task The_show_all_columns_link_appears_when_columns_can_hide_and_not_when_all_are_shown()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        Assert.EndsWith("?columns=all", document.Case("data-table--default").QuerySelector(".data-table__all-columns a")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Equal("Show all columns", document.Case("data-table--default").QuerySelector(".data-table__all-columns a")!.TextContent);
        var allColumns = document.Case("data-table--all-columns");
        Assert.Null(allColumns.QuerySelector(".data-table__all-columns"));
        Assert.Contains("data-table--all-columns", allColumns.QuerySelector("table")!.ClassList);
        Assert.Contains("data-table--sticky-first-column", allColumns.QuerySelector("table")!.ClassList);
    }

    [Fact]
    public async Task The_filter_is_a_get_form_with_apply_and_clear()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var form = document.Case("data-table--with-filter").QuerySelector("form.data-table-filter")!;

        Assert.Equal("get", form.GetAttribute("method"));
        Assert.Equal("Apply filters", form.QuerySelector("button")!.TextContent.Trim());
        Assert.Equal("Clear", form.QuerySelector("a")!.TextContent);
        Assert.Equal("/style-guide/data-table/", form.QuerySelector("a")!.GetAttribute("href"));
        Assert.NotNull(form.QuerySelector("input[name='maximum-price']"));
    }

    [Fact]
    public async Task Pagination_is_rendered_under_the_table()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        Assert.NotNull(document.Case("data-table--with-pagination").QuerySelector("nav.pagination"));
        Assert.Null(document.Case("data-table--default").QuerySelector("nav.pagination"));
    }

    [Fact]
    public async Task Empty_shows_the_empty_state_in_one_full_width_cell()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var body = document.Case("data-table--empty").QuerySelector("tbody")!;

        var cell = Assert.Single(body.QuerySelectorAll("td"));
        Assert.Equal("5", cell.GetAttribute("colspan"));
        Assert.NotNull(cell.QuerySelector(".empty-state"));
    }

    [Fact]
    public async Task A_stale_row_carries_the_stale_state()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var rows = document.Case("data-table--stale-row").QuerySelectorAll("tbody tr");

        Assert.Null(rows[0].GetAttribute("data-state"));
        Assert.Equal("stale", rows[1].GetAttribute("data-state"));
    }

    [Fact]
    public async Task Compact_footer_and_hidden_caption_cases_render_their_options()
    {
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        Assert.Contains("data-table--compact", document.Case("data-table--compact").QuerySelector("table")!.ClassList);
        Assert.Equal("Total", document.Case("data-table--with-footer").QuerySelector("tfoot th")!.TextContent);
        Assert.Contains("visually-hidden", document.Case("data-table--hidden-caption").QuerySelector("caption")!.ClassList);
    }
}
