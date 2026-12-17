using VirtualEconomyIndex.Web.Seo.QueryParameters;

namespace VirtualEconomyIndex.Web.Tests.Seo.QueryParameters;

public sealed class PaginationWindowTests
{
    [Fact]
    public void A_short_list_shows_every_page()
    {
        var window = PaginationWindow.Create(3, 250, 100);

        Assert.NotNull(window);
        Assert.Equal(3, window.TotalPages);
        Assert.Equal(new int?[] { 1, 2, 3 }, window.PageNumbers);
        Assert.True(window.HasPrevious);
        Assert.False(window.HasNext);
    }

    [Fact]
    public void A_page_beyond_the_last_gives_null()
    {
        Assert.Null(PaginationWindow.Create(4, 250, 100));
    }

    [Fact]
    public void An_empty_list_has_one_page()
    {
        var window = PaginationWindow.Create(1, 0, 50);

        Assert.NotNull(window);
        Assert.Equal(1, window.TotalPages);
        Assert.Equal(new int?[] { 1 }, window.PageNumbers);
        Assert.False(window.HasPrevious);
        Assert.False(window.HasNext);
        Assert.Null(PaginationWindow.Create(2, 0, 50));
    }

    [Fact]
    public void Ten_pages_are_all_listed_and_eleven_are_windowed()
    {
        Assert.Equal(Enumerable.Range(1, 10).Select(page => (int?)page), PaginationWindow.Create(5, 1000, 100)!.PageNumbers);
        Assert.Equal(new int?[] { 1, null, 3, 4, 5, 6, 7, null, 11 }, PaginationWindow.Create(5, 1001, 100)!.PageNumbers);
    }

    [Fact]
    public void A_middle_page_shows_first_last_and_two_either_side()
    {
        var window = PaginationWindow.Create(7, 2000, 100);

        Assert.NotNull(window);
        Assert.Equal(20, window.TotalPages);
        Assert.Equal(new int?[] { 1, null, 5, 6, 7, 8, 9, null, 20 }, window.PageNumbers);
        Assert.True(window.HasPrevious);
        Assert.True(window.HasNext);
    }

    [Fact]
    public void The_first_and_last_pages_have_no_gap_next_to_the_edge()
    {
        Assert.Equal(new int?[] { 1, 2, 3, null, 20 }, PaginationWindow.Create(1, 2000, 100)!.PageNumbers);
        Assert.Equal(new int?[] { 1, null, 18, 19, 20 }, PaginationWindow.Create(20, 2000, 100)!.PageNumbers);
        Assert.Equal(new int?[] { 1, 2, 3, 4, 5, null, 20 }, PaginationWindow.Create(3, 2000, 100)!.PageNumbers);
        Assert.Equal(new int?[] { 1, 2, 3, 4, 5, 6, null, 20 }, PaginationWindow.Create(4, 2000, 100)!.PageNumbers);
    }

    [Theory]
    [InlineData(0, 10, 10)]
    [InlineData(1, -1, 10)]
    [InlineData(1, 10, 0)]
    public void Invalid_arguments_throw(int currentPage, int totalItems, int pageSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PaginationWindow.Create(currentPage, totalItems, pageSize));
    }
}
