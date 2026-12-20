namespace VirtualEconomyIndex.Web.Pages.StyleGuide.Fixtures;

/// <summary>Static sample data of the Pagination style guide entry (convention C5 of the DES task file).</summary>
public static class PaginationFixtures
{
    /// <summary>The URL of page 1; the query string is kept on every page.</summary>
    public const string BaseUrl = "/cs2/rifles/ak-47/?sort=price-ascending";

    /// <summary>The first page of a list.</summary>
    public const int FirstPage = 1;

    /// <summary>A page in the middle of a forty-page list.</summary>
    public const int MiddlePage = 20;

    /// <summary>The last page of a forty-page list.</summary>
    public const int LastPage = 40;

    /// <summary>A list of three pages.</summary>
    public const int ThreePages = 3;

    /// <summary>The page shown in the three-page list: the middle one.</summary>
    public const int ThreePagesCurrent = 2;

    /// <summary>The number of pages of the forty-page list.</summary>
    public const int FortyPages = 40;
}
