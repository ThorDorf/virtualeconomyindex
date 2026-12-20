using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Pagination;

namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the DataTable style guide entry (convention C5 of the DES task file).</summary>
public static class DataTableFixtures
{
    /// <summary>The caption of every case.</summary>
    public const string Caption = "AK-47 skins by price";

    /// <summary>The name of the filter partial of the with-filter case.</summary>
    public const string FilterPartial = "/Components/DataTable/StyleGuideFilter.cshtml";

    /// <summary>The page shown in the with-pagination case.</summary>
    public const int CurrentPage = 3;

    /// <summary>The number of pages in the with-pagination case.</summary>
    public const int TotalPages = 12;

    /// <summary>The page 1 address of the with-pagination case.</summary>
    public const string PaginationBaseUrl = "/style-guide/data-table/";

    /// <summary>A name of 60 characters, the longest realistic item name.</summary>
    public const string LongName = "StatTrak™ M4A1-S | Welcome to the Jungle (Battle-Scarred) XX";

    /// <summary>The key of each column.</summary>
    public static class Keys
    {
        public const string Name = "name";
        public const string Price = "price";
        public const string Change = "change";
        public const string Listings = "listings";
        public const string Updated = "updated";
    }

    /// <summary>One sample item.</summary>
    /// <param name="Name">The item name.</param>
    /// <param name="Price">The price in United States dollars.</param>
    /// <param name="ChangePercent">The change over seven days in percent.</param>
    /// <param name="Listings">The number of listings.</param>
    /// <param name="Updated">The relative time of the last update.</param>
    public sealed record Item(string Name, decimal Price, decimal ChangePercent, long Listings, string Updated);

    /// <summary>The sample items, cheapest last.</summary>
    public static IReadOnlyList<Item> Items { get; } =
    [
        new("AK-47 | Redline (Field-Tested)", 31.20m, 4.1m, 1842, "4 minutes ago"),
        new("AK-47 | Asiimov (Field-Tested)", 24.80m, -1.3m, 960, "6 minutes ago"),
        new("AK-47 | Vulcan (Minimal Wear)", 18.45m, 0.8m, 412, "9 minutes ago"),
        new("AK-47 | Slate (Factory New)", 7.90m, -0.2m, 2210, "12 minutes ago"),
        new("AK-47 | Safari Mesh (Battle-Scarred)", 0.64m, 0m, 5120, "3 minutes ago"),
    ];

    /// <summary>The columns: name always; price, 7 days and listings from 48 rem; update from 64 rem.</summary>
    public static IReadOnlyList<ColumnDefinition> Columns { get; } =
    [
        new(Keys.Name, "Name", Numeric: false, Sortable: true, Priority: 1),
        new(Keys.Price, "Price", Numeric: true, Sortable: true, Priority: 1),
        new(Keys.Change, "7 days", Numeric: true, Sortable: true, Priority: 2),
        new(Keys.Listings, "Listings", Numeric: true, Sortable: false, Priority: 2),
        new(Keys.Updated, "Updated", Numeric: false, Sortable: false, Priority: 3),
    ];

    /// <summary>The sort of the sorted-descending case: price, largest first.</summary>
    public static SortState PriceDescending { get; } = new(Keys.Price, SortDirection.Descending);

    /// <summary>The sort of the default case: name, smallest first.</summary>
    public static SortState NameAscending { get; } = new(Keys.Name, SortDirection.Ascending);

    /// <summary>The pagination of the with-pagination case.</summary>
    public static PaginationModel Pagination { get; } = new(CurrentPage, TotalPages, PaginationBaseUrl);

    /// <summary>The five sample rows; every number is printed by the formatter.</summary>
    public static IReadOnlyList<DataTableRow> CreateRows(IDisplayFormatter formatter, bool staleThirdRow = false)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        return Items.Select((item, index) => CreateRow(formatter, item, staleThirdRow && index == 2)).ToList();
    }

    /// <summary>One row whose name is 60 characters and whose price has seven digits.</summary>
    public static IReadOnlyList<DataTableRow> CreateLongContentRows(IDisplayFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        return
        [
            CreateRow(formatter, new Item(LongName, 1234567.89m, 12.5m, 1234567, "4 minutes ago"), stale: false),
            CreateRow(formatter, Items[0], stale: false),
        ];
    }

    /// <summary>A footer row with a total.</summary>
    public static DataTableRow CreateFooter(IDisplayFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        var total = Items.Sum(item => item.Price);
        return new DataTableRow(new Dictionary<string, IHtmlContent>
        {
            [Keys.Name] = new HtmlString("Total"),
            [Keys.Price] = Numeric(formatter.FormatPrice(total)),
            [Keys.Listings] = Numeric(formatter.FormatCount(Items.Sum(item => item.Listings), CountContext.Table)),
        });
    }

    private static DataTableRow CreateRow(IDisplayFormatter formatter, Item item, bool stale) =>
        new(
            new Dictionary<string, IHtmlContent>
            {
                [Keys.Name] = new HtmlString(System.Net.WebUtility.HtmlEncode(item.Name)),
                [Keys.Price] = Numeric(formatter.FormatPrice(item.Price)),
                [Keys.Change] = Numeric(formatter.FormatChangePercent(item.ChangePercent)),
                [Keys.Listings] = Numeric(formatter.FormatCount(item.Listings, CountContext.Table)),
                [Keys.Updated] = new HtmlString(System.Net.WebUtility.HtmlEncode(item.Updated)),
            },
            stale);

    private static HtmlString Numeric(string formatted) =>
        new("<span class=\"numeric\">" + System.Net.WebUtility.HtmlEncode(formatted) + "</span>");
}
