namespace VirtualEconomyIndex.Web.Seo.QueryParameters;

/// <summary>The page links of one list: which numbers to show and whether previous and next exist.</summary>
public sealed class PaginationWindow
{
    /// <summary>Pages are all listed up to this many; beyond it a window is shown.</summary>
    private const int MaximumPagesListedInFull = 10;

    private const int PagesEitherSideOfCurrent = 2;

    private PaginationWindow(int currentPage, int totalPages, IReadOnlyList<int?> pageNumbers)
    {
        CurrentPage = currentPage;
        TotalPages = totalPages;
        PageNumbers = pageNumbers;
    }

    public int CurrentPage { get; }

    public int TotalPages { get; }

    public bool HasPrevious => CurrentPage > 1;

    public bool HasNext => CurrentPage < TotalPages;

    /// <summary>Page numbers to link; <c>null</c> marks a gap.</summary>
    public IReadOnlyList<int?> PageNumbers { get; }

    /// <summary>Returns <c>null</c> when <paramref name="currentPage"/> is above the last page (the caller answers 404).</summary>
    public static PaginationWindow? Create(int currentPage, int totalItems, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(currentPage, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(totalItems);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        var totalPages = Math.Max(1, (int)(((long)totalItems + pageSize - 1) / pageSize));
        if (currentPage > totalPages)
        {
            return null;
        }

        var pageNumbers = new List<int?>();
        if (totalPages <= MaximumPagesListedInFull)
        {
            for (var page = 1; page <= totalPages; page++)
            {
                pageNumbers.Add(page);
            }
        }
        else
        {
            var windowStart = Math.Max(1, currentPage - PagesEitherSideOfCurrent);
            var windowEnd = Math.Min(totalPages, currentPage + PagesEitherSideOfCurrent);

            if (windowStart > 1)
            {
                pageNumbers.Add(1);
                if (windowStart > 2)
                {
                    pageNumbers.Add(null);
                }
            }

            for (var page = windowStart; page <= windowEnd; page++)
            {
                pageNumbers.Add(page);
            }

            if (windowEnd < totalPages)
            {
                if (windowEnd < totalPages - 1)
                {
                    pageNumbers.Add(null);
                }

                pageNumbers.Add(totalPages);
            }
        }

        return new PaginationWindow(currentPage, totalPages, pageNumbers);
    }
}
