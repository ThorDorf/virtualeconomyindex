using Microsoft.AspNetCore.Http;
using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Tests.Components.DataTable;

public sealed class DataTableUrlBuilderTests
{
    private const string Path = "/cs2/weapons/ak-47/";

    [Fact]
    public void An_inactive_column_sorts_ascending()
    {
        var url = DataTableUrlBuilder.SortUrl(Path, QueryString.Empty, "name", new SortState("price", SortDirection.Descending));

        Assert.Equal(Path + "?sort=name&direction=ascending", url);
    }

    [Fact]
    public void The_active_ascending_column_toggles_to_descending()
    {
        var url = DataTableUrlBuilder.SortUrl(Path, new QueryString("?sort=price&direction=ascending"), "price", new SortState("price", SortDirection.Ascending));

        Assert.Equal(Path + "?sort=price&direction=descending", url);
    }

    [Fact]
    public void The_active_descending_column_toggles_to_ascending()
    {
        var url = DataTableUrlBuilder.SortUrl(Path, QueryString.Empty, "price", new SortState("price", SortDirection.Descending));

        Assert.Equal(Path + "?sort=price&direction=ascending", url);
    }

    [Fact]
    public void Other_parameters_are_kept_in_order()
    {
        var url = DataTableUrlBuilder.SortUrl(Path, new QueryString("?rarity=covert&page=2&sort=name&direction=ascending"), "price", null);

        Assert.Equal(Path + "?rarity=covert&page=2&sort=price&direction=ascending", url);
    }

    [Fact]
    public void All_columns_keeps_the_sort_and_adds_columns_all_once()
    {
        Assert.Equal(Path + "?sort=name&direction=ascending&columns=all", DataTableUrlBuilder.AllColumnsUrl(Path, new QueryString("?columns=all&sort=name&direction=ascending")));
        Assert.Equal(Path + "?columns=all", DataTableUrlBuilder.AllColumnsUrl(Path, QueryString.Empty));
    }

    [Fact]
    public void A_sort_link_keeps_all_columns()
    {
        Assert.Equal(Path + "?columns=all&sort=name&direction=ascending", DataTableUrlBuilder.SortUrl(Path, new QueryString("?columns=all"), "name", null));
    }

    [Fact]
    public void Removing_sort_direction_and_columns_gives_the_bare_url()
    {
        Assert.Equal(Path, DataTableUrlBuilder.BareUrl(Path, new QueryString("?sort=name&direction=descending&columns=all")));
        Assert.Equal(Path + "?rarity=covert", DataTableUrlBuilder.BareUrl(Path, new QueryString("?sort=name&rarity=covert")));
    }
}
