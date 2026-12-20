using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.DataTable;

/// <summary>Markup of the data table style guide cases (convention C6 of the DES task file).</summary>
public sealed class DataTableMarkupTests
{
    private static readonly string[] CaseNames =
    [
        "data-table--default",
        "data-table--sorted-descending",
        "data-table--compact",
        "data-table--with-filter",
        "data-table--with-pagination",
        "data-table--all-columns",
        "data-table--empty",
        "data-table--stale-row",
        "data-table--with-footer",
        "data-table--long-content",
        "data-table--hidden-caption",
    ];

    public static TheoryData<string> Cases()
    {
        var data = new TheoryData<string>();
        foreach (var name in CaseNames)
        {
            data.Add(name);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Every_case_is_a_real_table_with_a_caption_and_a_named_focusable_scroll_region(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case(caseName);

        var region = stage.QuerySelector("div.data-table__scroll");
        var caption = stage.QuerySelector("table.data-table > caption.data-table__caption");

        Assert.NotNull(region);
        Assert.NotNull(caption);
        Assert.Equal("0", region.GetAttribute("tabindex"));
        Assert.Equal("region", region.GetAttribute("role"));
        Assert.False(string.IsNullOrWhiteSpace(caption.Id));
        Assert.Equal(caption.Id, region.GetAttribute("aria-labelledby"));
        Assert.Equal("AK-47 skins by price", caption.TextContent.Trim());
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Every_heading_cell_has_scope_column_and_every_body_row_starts_with_a_row_header(string caseName)
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case(caseName);

        foreach (var heading in stage.QuerySelectorAll("thead th"))
        {
            Assert.Equal("col", heading.GetAttribute("scope"));
        }

        foreach (var row in stage.QuerySelectorAll("tbody tr:not(.data-table__empty-row)"))
        {
            var first = row.Children[0];
            Assert.Equal("TH", first.TagName);
            Assert.Equal("row", first.GetAttribute("scope"));
            Assert.All(row.Children.Skip(1), cell => Assert.Equal("TD", cell.TagName));
        }
    }

    [Fact]
    public async Task Caption_identifiers_are_unique_on_the_page()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var identifiers = document.Document.QuerySelectorAll("caption.data-table__caption").Select(caption => caption.Id).ToList();

        Assert.Equal(CaseNames.Length, identifiers.Count);
        Assert.Equal(identifiers.Count, identifiers.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task Every_sortable_header_has_aria_sort_and_a_link_and_the_active_one_an_arrow()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--sorted-descending");

        var headings = stage.QuerySelectorAll("thead th").ToList();
        var sortable = headings.Where(heading => heading.QuerySelector("a.data-table__sort") is not null).ToList();

        Assert.Equal(3, sortable.Count);
        Assert.All(sortable, heading => Assert.NotNull(heading.GetAttribute("aria-sort")));
        Assert.All(headings.Except(sortable), heading => Assert.Null(heading.GetAttribute("aria-sort")));

        var active = Assert.Single(headings, heading => heading.GetAttribute("aria-sort") == "descending");
        Assert.Equal("Price", active.TextContent.Trim());
        Assert.NotNull(active.QuerySelector("a svg.icon"));
        Assert.Equal("?sort=price&direction=ascending", active.QuerySelector("a")!.GetAttribute("href")!.Replace("/style-guide/data-table/", string.Empty, StringComparison.Ordinal));
        Assert.Single(stage.QuerySelectorAll("thead svg"));
    }

    [Fact]
    public async Task An_inactive_sortable_header_is_none_and_links_to_ascending()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--sorted-descending");

        var name = stage.QuerySelectorAll("thead th").First(heading => heading.TextContent.Trim() == "Name");

        Assert.Equal("none", name.GetAttribute("aria-sort"));
        Assert.EndsWith("?sort=name&direction=ascending", name.QuerySelector("a")!.GetAttribute("href"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_default_case_is_sorted_by_name_ascending_and_the_name_link_toggles_to_descending()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--default");

        var name = stage.QuerySelectorAll("thead th").First(heading => heading.TextContent.Trim() == "Name");

        Assert.Equal("ascending", name.GetAttribute("aria-sort"));
        Assert.EndsWith("?sort=name&direction=descending", name.QuerySelector("a")!.GetAttribute("href"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Numeric_columns_are_marked_in_the_heading_and_the_cells()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--default");

        var firstRow = stage.QuerySelector("tbody tr")!;

        Assert.Equal(3, stage.QuerySelectorAll("thead th.data-table__numeric").Length);
        Assert.Equal(3, firstRow.QuerySelectorAll("td.data-table__numeric.numeric").Length);
        Assert.Equal("$31.20", firstRow.QuerySelectorAll("td.data-table__numeric")[0].TextContent.Trim());
    }

    [Fact]
    public async Task Columns_of_priority_two_and_three_are_marked_and_the_show_all_columns_link_follows_the_table()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--default");

        Assert.Equal(2, stage.QuerySelectorAll("thead th[data-priority=\"2\"]").Length);
        Assert.Single(stage.QuerySelectorAll("thead th[data-priority=\"3\"]"));
        Assert.Equal(5, stage.QuerySelector("tbody tr")!.Children.Length);

        var link = stage.QuerySelector("p.data-table__columns > a");
        Assert.NotNull(link);
        Assert.Equal("Show all columns", link.TextContent);
        Assert.EndsWith("?columns=all", link.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Equal("priority", stage.QuerySelector("table")!.GetAttribute("data-columns"));
    }

    [Fact]
    public async Task The_all_columns_case_marks_the_table_and_offers_the_way_back()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--all-columns");

        var table = stage.QuerySelector("table.data-table")!;
        var link = stage.QuerySelector("p.data-table__columns > a");

        Assert.Equal("all", table.GetAttribute("data-columns"));
        Assert.Contains("data-table--sticky-first-column", table.ClassName, StringComparison.Ordinal);
        Assert.Equal("Show fewer columns", link?.TextContent);
        Assert.False(link!.GetAttribute("href")!.Contains("columns", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_compact_case_carries_the_compact_modifier_and_the_others_do_not()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        Assert.NotNull(document.Case("data-table--compact").QuerySelector("table.data-table--compact"));
        Assert.Null(document.Case("data-table--default").QuerySelector("table.data-table--compact"));
    }

    [Fact]
    public async Task The_filter_is_a_get_form_with_apply_and_clear_before_the_table()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--with-filter");

        var form = stage.QuerySelector("form.data-table-filter");

        Assert.NotNull(form);
        Assert.Equal("get", form.GetAttribute("method"));
        Assert.NotNull(form.QuerySelector("input[name=\"query\"]"));
        Assert.Equal("Apply filters", form.QuerySelector("button.button--secondary")?.TextContent.Trim());
        var clear = form.QuerySelector("a.data-table-filter__clear");
        Assert.Equal("Clear", clear?.TextContent);
        Assert.Equal("/style-guide/data-table/", clear!.GetAttribute("href"));
        Assert.Equal(form, stage.Children[0]);
        Assert.Null(document.Case("data-table--default").QuerySelector("form"));
    }

    [Fact]
    public async Task The_pagination_case_prints_the_pagination_component_below_the_table()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--with-pagination");

        var navigation = stage.QuerySelector("nav.pagination");

        Assert.NotNull(navigation);
        Assert.Equal("Page 3 of 12", navigation.QuerySelector(".pagination__status")?.TextContent);
        Assert.Null(document.Case("data-table--default").QuerySelector("nav.pagination"));
    }

    [Fact]
    public async Task With_no_rows_one_full_width_cell_holds_the_empty_state_and_the_filter_can_be_cleared()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--empty");

        var bodyRows = stage.QuerySelectorAll("tbody tr");
        var cell = Assert.Single(bodyRows).QuerySelector("td");

        Assert.Equal("5", cell!.GetAttribute("colspan"));
        Assert.NotNull(cell.QuerySelector(".empty-state"));
        Assert.Equal("empty", cell.GetAttribute("data-state"));
        Assert.Equal("No results", cell.QuerySelector(".empty-state__title")?.TextContent);
        Assert.Equal("/style-guide/data-table/", cell.QuerySelector(".empty-state a")?.GetAttribute("href"));
    }

    [Fact]
    public async Task A_stale_row_carries_the_stale_state_and_no_other_row_does()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var stale = Assert.Single(document.Case("data-table--stale-row").QuerySelectorAll("tbody tr[data-state=\"stale\"]"));

        Assert.Contains("AK-47 | Vulcan", stale.TextContent, StringComparison.Ordinal);
        Assert.Empty(document.Case("data-table--default").QuerySelectorAll("[data-state=\"stale\"]"));
    }

    [Fact]
    public async Task The_footer_row_is_printed_in_a_table_footer_with_a_row_header()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--with-footer");

        var footerRow = stage.QuerySelector("table > tfoot > tr");

        Assert.NotNull(footerRow);
        Assert.Equal("row", footerRow.Children[0].GetAttribute("scope"));
        Assert.Equal("Total", footerRow.Children[0].TextContent);
        Assert.Equal(5, footerRow.Children.Length);
        Assert.Null(document.Case("data-table--default").QuerySelector("tfoot"));
    }

    [Fact]
    public async Task A_missing_cell_prints_the_missing_value_not_an_empty_cell()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var footerRow = document.Case("data-table--with-footer").QuerySelector("tfoot tr")!;

        var changeCell = footerRow.Children[2];

        Assert.Contains("No data", changeCell.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_long_content_case_prints_the_sixty_character_name_and_the_seven_digit_price()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");
        var stage = document.Case("data-table--long-content");

        var first = stage.QuerySelector("tbody tr")!;

        Assert.Equal(60, first.Children[0].TextContent.Trim().Length);
        Assert.Equal("$1,234,568", first.Children[1].TextContent.Trim());
    }

    [Fact]
    public async Task The_hidden_caption_stays_in_the_table_and_is_visually_hidden()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var caption = document.Case("data-table--hidden-caption").QuerySelector("caption")!;
        var visible = document.Case("data-table--default").QuerySelector("caption")!;

        Assert.Contains("visually-hidden", caption.ClassName, StringComparison.Ordinal);
        Assert.DoesNotContain("visually-hidden", visible.ClassName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_page_loads_no_script_for_the_component()
    {
        using var factory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(factory, "data-table");

        var scripts = document.Document.QuerySelectorAll("div.style-guide script");

        Assert.Empty(scripts);
        Assert.Empty(document.Document.QuerySelectorAll("section[data-style-guide-case] [onclick], section[data-style-guide-case] [data-enhance]"));
    }
}
