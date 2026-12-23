using VirtualEconomyIndex.Web.Components.Pagination;

namespace VirtualEconomyIndex.Web.Tests.Components.Pagination;

/// <summary>Pure logic of the pagination bar (convention C6 of the DES task file): entries and page URLs.</summary>
public sealed class PaginationBuilderTests
{
    private const string BaseUrl = "/cs2/rifles/ak-47/?sort=price-ascending";

    [Theory]
    [InlineData(1, "1*,2,3,…,10,20,30,40,>")]
    [InlineData(2, "<,1,2*,3,4,…,10,20,30,40,>")]
    [InlineData(3, "<,1,2,3*,4,5,…,10,20,30,40,>")]
    [InlineData(4, "<,1,2,3,4*,5,6,…,10,20,30,40,>")]
    [InlineData(20, "<,1,10,…,15,16,17,18,19,20*,21,22,23,24,25,…,30,40,>")]
    [InlineData(40, "<,1,10,20,30,…,35,36,37,38,39,40*")]
    [InlineData(39, "<,1,10,20,30,…,37,38,39*,40,>")]
    public void Forty_pages_show_the_neighbours_the_first_and_last_page_and_ellipses(int currentPage, string expected)
    {
        var entries = PaginationBuilder.Build(new PaginationModel(currentPage, 40, BaseUrl));

        Assert.Equal(expected, Describe(entries));
    }

    [Theory]
    [InlineData(12)]
    [InlineData(94)]
    [InlineData(100)]
    public void Every_page_is_at_most_two_clicks_from_the_first_one(int totalPages)
    {
        HashSet<int> reached = [1];
        for (var click = 1; click <= 2; click++)
        {
            reached.UnionWith([.. reached.SelectMany(page => PaginationBuilder.Build(new PaginationModel(page, totalPages, BaseUrl))).Where(entry => entry.Url is not null).Select(entry => entry.PageNumber)]);
        }

        Assert.Equal(totalPages, reached.Count);
    }

    [Fact]
    public void Two_pages_on_the_second_page_show_previous_and_no_ellipsis()
    {
        var entries = PaginationBuilder.Build(new PaginationModel(2, 2, BaseUrl));

        Assert.Equal("<,1,2*", Describe(entries));
    }

    [Fact]
    public void Three_pages_on_the_middle_page_show_both_neighbours()
    {
        var entries = PaginationBuilder.Build(new PaginationModel(2, 3, BaseUrl));

        Assert.Equal("<,1,2*,3,>", Describe(entries));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void One_page_or_none_renders_no_entries(int totalPages)
    {
        var entries = PaginationBuilder.Build(new PaginationModel(1, totalPages, BaseUrl));

        Assert.Empty(entries);
    }

    [Fact]
    public void Page_one_links_to_the_base_url_unchanged()
    {
        var entries = PaginationBuilder.Build(new PaginationModel(1, 40, BaseUrl));

        Assert.Equal(BaseUrl, Assert.Single(entries, entry => entry.Kind == PaginationEntryKind.Page && entry.PageNumber == 1).Url);
    }

    [Fact]
    public void Other_pages_keep_the_base_query_string_and_add_the_page_parameter()
    {
        var entries = PaginationBuilder.Build(new PaginationModel(20, 40, BaseUrl));

        Assert.Equal("/cs2/rifles/ak-47/?sort=price-ascending&page=18", entries.Single(entry => entry.PageNumber == 18).Url);
        Assert.Equal("/cs2/rifles/ak-47/?sort=price-ascending&page=19", entries.Single(entry => entry.Kind == PaginationEntryKind.Previous).Url);
        Assert.Null(entries.First(entry => entry.Kind == PaginationEntryKind.Ellipsis).Url);
    }

    [Fact]
    public void The_current_page_is_the_only_entry_marked_current()
    {
        var entries = PaginationBuilder.Build(new PaginationModel(20, 40, BaseUrl));

        var current = Assert.Single(entries, entry => entry.IsCurrent);
        Assert.Equal(20, current.PageNumber);
    }

    [Theory]
    [InlineData("/cs2/rifles/", 2, "/cs2/rifles/?page=2")]
    [InlineData("/cs2/rifles/?sort=price&page=3", 5, "/cs2/rifles/?sort=price&page=5")]
    [InlineData("/cs2/rifles/?page=3&sort=price", 5, "/cs2/rifles/?sort=price&page=5")]
    [InlineData("/cs2/rifles/?sort=price", 1, "/cs2/rifles/?sort=price")]
    [InlineData("/cs2/rifles/?sort=price&page=3", 1, "/cs2/rifles/?sort=price&page=3")]
    [InlineData("/cs2/rifles/?sort=price#top", 2, "/cs2/rifles/?sort=price&page=2#top")]
    public void Page_urls_replace_or_add_the_page_parameter_and_keep_the_rest(string baseUrl, int pageNumber, string expected)
    {
        Assert.Equal(expected, PaginationBuilder.BuildPageUrl(baseUrl, pageNumber));
    }

    [Fact]
    public void A_current_page_beyond_the_last_page_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PaginationBuilder.Build(new PaginationModel(41, 40, BaseUrl)));
    }

    [Fact]
    public void A_current_page_below_one_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PaginationBuilder.Build(new PaginationModel(0, 40, BaseUrl)));
    }

    [Fact]
    public void A_blank_base_url_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => PaginationBuilder.Build(new PaginationModel(1, 40, " ")));
    }

    /// <summary>One token per entry: "&lt;" Previous, "&gt;" Next, "…" ellipsis, otherwise the page number with "*" for the current page.</summary>
    private static string Describe(IReadOnlyList<PaginationEntry> entries)
    {
        return string.Join(",", entries.Select(entry => entry.Kind switch
        {
            PaginationEntryKind.Previous => "<",
            PaginationEntryKind.Next => ">",
            PaginationEntryKind.Ellipsis => "…",
            _ => entry.PageNumber.ToString(System.Globalization.CultureInfo.InvariantCulture) + (entry.IsCurrent ? "*" : string.Empty),
        }));
    }
}
