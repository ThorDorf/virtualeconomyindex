using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Pagination;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the DataTable style guide entry (convention C5 of the DES task file).</summary>
public static class DataTableFixtures
{
    /// <summary>The caption of every case.</summary>
    public const string Caption = "AK-47 skins by price";

    /// <summary>The filter partial of the with-filter case.</summary>
    public const string FilterPartial = "/Components/DataTable/StyleGuideFilterFields.cshtml";

    /// <summary>The label of the sample filter field.</summary>
    public const string FilterLabel = "Highest price";

    /// <summary>Name, price (sortable), 24 hours, listings (priority 2) and updated (priority 3).</summary>
    public static IReadOnlyList<ColumnDefinition> Columns { get; } =
    [
        new("name", "Name", Sortable: true),
        new("price", "Price", Numeric: true, Sortable: true),
        new("change", "24 hours", Numeric: true),
        new("listings", "Listings", Numeric: true, Priority: 2),
        new("updated", "Updated", Priority: 3, Width: "10rem"),
    ];

    /// <summary>Five rows.</summary>
    public static IReadOnlyList<DataTableRow> Rows { get; } =
    [
        Row("AK-47 | Redline", "$31.20", "+4.1%", "1,204", "4 minutes ago"),
        Row("AK-47 | Asiimov", "$58.75", "-1.3%", "812", "6 minutes ago"),
        Row("AK-47 | Vulcan", "$142.10", "0.0%", "305", "9 minutes ago"),
        Row("AK-47 | Slate", "$4.86", "+0.4%", "9,880", "2 minutes ago"),
        Row("AK-47 | Fire Serpent", "$1,064.00", "-2.8%", "47", "12 minutes ago"),
    ];

    /// <summary>The rows with the second one stale.</summary>
    public static IReadOnlyList<DataTableRow> RowsWithStale { get; } =
    [
        Rows[0],
        Rows[1] with { Stale = true },
        Rows[2],
    ];

    /// <summary>A row whose name is 60 characters and whose price has seven digits.</summary>
    public static IReadOnlyList<DataTableRow> LongContentRows { get; } =
    [
        Row("StatTrak™ M9 Bayonet | Crimson Web (Factory New) Souvenir XL", "$1,284,500.00", "+12.6%", "1", "3 hours ago"),
        Rows[0],
    ];

    /// <summary>The totals row of the with-footer case.</summary>
    public static DataTableRow Footer { get; } = Row("Total", "$1,300.91", "", "12,248", "");

    /// <summary>The descending price sort.</summary>
    public static SortState SortedByPriceDescending { get; } = new("price", SortDirection.Descending);

    /// <summary>Page 3 of 40.</summary>
    public static PaginationModel Pagination { get; } = new(3, 40, "/style-guide/data-table/");

    private static DataTableRow Row(string name, string price, string change, string listings, string updated) =>
        new(new Dictionary<string, IHtmlContent>
        {
            ["name"] = new HtmlString(System.Net.WebUtility.HtmlEncode(name)),
            ["price"] = new HtmlString(price),
            ["change"] = new HtmlString(change),
            ["listings"] = new HtmlString(listings),
            ["updated"] = new HtmlString(updated),
        });
}
