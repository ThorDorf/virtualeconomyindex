namespace VirtualEconomyIndex.Data.Queries;

/// <summary>A page of a list: the page number counts from 1 and the page size is from 1 to 500.</summary>
public sealed record PagedRequest
{
    private const int MinimumPageNumber = 1;
    private const int MinimumPageSize = 1;
    private const int MaximumPageSize = 500;

    public PagedRequest(int pageNumber, int pageSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, MinimumPageNumber);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, MinimumPageSize);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, MaximumPageSize);

        PageNumber = pageNumber;
        PageSize = pageSize;
    }

    public int PageNumber { get; }

    public int PageSize { get; }

    /// <summary>The number of rows to skip.</summary>
    public int Offset => (PageNumber - 1) * PageSize;
}
