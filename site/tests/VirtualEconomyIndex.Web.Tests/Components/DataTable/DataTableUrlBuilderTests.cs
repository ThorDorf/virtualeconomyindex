using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Tests.Components.DataTable;

/// <summary>Links of a data table (decision URL-4).</summary>
public sealed class DataTableUrlBuilderTests
{
    private const string Path = "/cs2/rifles/ak-47/";

    [Fact]
    public void A_sort_link_on_a_bare_url_adds_sort_and_direction()
    {
        var url = DataTableUrlBuilder.BuildSortUrl(Path, null, "price", SortDirection.Ascending);

        Assert.Equal("/cs2/rifles/ak-47/?sort=price&direction=ascending", url);
    }

    [Fact]
    public void A_sort_link_replaces_the_current_sort_and_keeps_filters_in_order()
    {
        var url = DataTableUrlBuilder.BuildSortUrl(Path, "?wear=field-tested&sort=name&direction=ascending&query=red%20line", "price", SortDirection.Descending);

        Assert.Equal("/cs2/rifles/ak-47/?wear=field-tested&query=red%20line&sort=price&direction=descending", url);
    }

    [Fact]
    public void A_sort_link_drops_the_page_but_keeps_the_columns_choice()
    {
        var url = DataTableUrlBuilder.BuildSortUrl(Path, "page=4&columns=all", "name", SortDirection.Ascending);

        Assert.Equal("/cs2/rifles/ak-47/?columns=all&sort=name&direction=ascending", url);
    }

    [Fact]
    public void The_all_columns_link_adds_columns_all_and_keeps_the_sort()
    {
        var url = DataTableUrlBuilder.BuildAllColumnsUrl(Path, "?sort=price&direction=descending");

        Assert.Equal("/cs2/rifles/ak-47/?sort=price&direction=descending&columns=all", url);
    }

    [Fact]
    public void The_all_columns_link_does_not_repeat_the_parameter()
    {
        var url = DataTableUrlBuilder.BuildAllColumnsUrl(Path, "columns=all");

        Assert.Equal("/cs2/rifles/ak-47/?columns=all", url);
    }

    [Fact]
    public void Removing_the_columns_choice_from_a_bare_query_yields_the_bare_url()
    {
        Assert.Equal(Path, DataTableUrlBuilder.BuildFewerColumnsUrl(Path, "?columns=all"));
        Assert.Equal(Path, DataTableUrlBuilder.BuildFewerColumnsUrl(Path, null));
        Assert.Equal(Path, DataTableUrlBuilder.BuildFewerColumnsUrl(Path, string.Empty));
    }

    [Fact]
    public void Removing_the_columns_choice_keeps_the_sort()
    {
        var url = DataTableUrlBuilder.BuildFewerColumnsUrl(Path, "sort=price&direction=descending&columns=all");

        Assert.Equal("/cs2/rifles/ak-47/?sort=price&direction=descending", url);
    }

    [Fact]
    public void The_bare_url_is_the_path_alone()
    {
        Assert.Equal(Path, DataTableUrlBuilder.BuildBareUrl(Path));
    }

    [Theory]
    [InlineData(null, "price", SortDirection.Ascending)]
    [InlineData("name", "price", SortDirection.Ascending)]
    [InlineData("price", "price", SortDirection.Descending)]
    public void A_heading_link_asks_for_ascending_unless_the_column_is_sorted_ascending(string? sortedKey, string columnKey, SortDirection expected)
    {
        var current = sortedKey is null ? null : new SortState(sortedKey, SortDirection.Ascending);

        Assert.Equal(expected, DataTableUrlBuilder.NextDirection(current, columnKey));
    }

    [Fact]
    public void A_descending_column_toggles_to_ascending()
    {
        var current = new SortState("price", SortDirection.Descending);

        Assert.Equal(SortDirection.Ascending, DataTableUrlBuilder.NextDirection(current, "price"));
    }

    [Theory]
    [InlineData(SortDirection.Ascending, "ascending")]
    [InlineData(SortDirection.Descending, "descending")]
    public void The_direction_value_is_the_word(SortDirection direction, string expected)
    {
        Assert.Equal(expected, DataTableUrlBuilder.DirectionValue(direction));
    }
}
