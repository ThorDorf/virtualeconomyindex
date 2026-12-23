namespace VirtualEconomyIndex.Web.Components.Pagination;

/// <summary>
/// Computes the entries of a pagination bar (design document section 4.3): Previous, the first page, up to five pages
/// centred on the current page, the last page and Next, with an ellipsis beside the pages around the current one.
/// A long list also links every tenth page, and such a page more neighbours, so that every page is two clicks from the
/// first one: search engines rarely follow a chain of twenty "Next" links to the items at its end.
/// The class has no dependencies and writes no text, so it can be tested without a web host.
/// </summary>
public static class PaginationBuilder
{
    /// <summary>The number of page numbers on each side of the current page (two, so five in all).</summary>
    public const int NeighbourRadius = 2;

    /// <summary>The distance between the further pages that are linked; a multiple of it when that would be more than ten links.</summary>
    public const int JumpStep = 10;

    private const string PageQueryParameter = "page";

    /// <summary>Returns the entries; an empty list when there is one page or none.</summary>
    public static IReadOnlyList<PaginationEntry> Build(PaginationModel model)
    {
        Validate(model);

        var entries = new List<PaginationEntry>();
        if (model.TotalPages <= 1)
        {
            return entries;
        }

        var currentPage = model.CurrentPage;
        var lastPage = model.TotalPages;

        if (currentPage > 1)
        {
            entries.Add(CreatePageEntry(PaginationEntryKind.Previous, model, currentPage - 1, false));
        }

        var step = JumpStep * (int)Math.Ceiling(lastPage / (double)(JumpStep * JumpStep));
        var radius = currentPage % step == 0 ? JumpStep / 2 : NeighbourRadius;
        var windowStart = Math.Max(1, currentPage - radius);
        var windowEnd = Math.Min(lastPage, currentPage + radius);
        var pageNumbers = Enumerable.Range(windowStart, windowEnd - windowStart + 1)
            .Concat(Enumerable.Range(1, lastPage / step).Select(jump => jump * step))
            .Append(1)
            .Append(lastPage)
            .Distinct()
            .Order();

        var previousPage = 0;
        foreach (var page in pageNumbers)
        {
            var bordersWindow = page == windowStart || previousPage == windowEnd;
            if (bordersWindow && previousPage > 0 && page > previousPage + 1)
            {
                entries.Add(CreateEllipsis());
            }

            entries.Add(CreatePageEntry(PaginationEntryKind.Page, model, page, page == currentPage));
            previousPage = page;
        }

        if (currentPage < lastPage)
        {
            entries.Add(CreatePageEntry(PaginationEntryKind.Next, model, currentPage + 1, false));
        }

        return entries;
    }

    /// <summary>
    /// The URL of one page. Page 1 is <paramref name="baseUrl"/> unchanged; any other page replaces an existing
    /// <c>page</c> parameter or appends one, and keeps every other parameter in its original order and encoding.
    /// </summary>
    public static string BuildPageUrl(string baseUrl, int pageNumber)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseUrl);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageNumber, 1);

        if (pageNumber == 1)
        {
            return baseUrl;
        }

        var fragmentStart = baseUrl.IndexOf('#', StringComparison.Ordinal);
        var fragment = fragmentStart < 0 ? string.Empty : baseUrl[fragmentStart..];
        var withoutFragment = fragmentStart < 0 ? baseUrl : baseUrl[..fragmentStart];

        var queryStart = withoutFragment.IndexOf('?', StringComparison.Ordinal);
        var path = queryStart < 0 ? withoutFragment : withoutFragment[..queryStart];
        var query = queryStart < 0 ? string.Empty : withoutFragment[(queryStart + 1)..];

        var parameters = query
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(parameter => !IsPageParameter(parameter))
            .ToList();
        parameters.Add($"{PageQueryParameter}={pageNumber.ToString(System.Globalization.CultureInfo.InvariantCulture)}");

        return $"{path}?{string.Join('&', parameters)}{fragment}";
    }

    /// <summary>Rejects values that would produce links to pages that do not exist.</summary>
    public static void Validate(PaginationModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentOutOfRangeException.ThrowIfLessThan(model.CurrentPage, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(model.TotalPages);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(model.CurrentPage, Math.Max(model.TotalPages, 1));
        ArgumentOutOfRangeException.ThrowIfLessThan(model.PageSize, 1);
        ArgumentException.ThrowIfNullOrWhiteSpace(model.BaseUrl);
    }

    private static bool IsPageParameter(string parameter)
    {
        var equalsIndex = parameter.IndexOf('=', StringComparison.Ordinal);
        var name = equalsIndex < 0 ? parameter : parameter[..equalsIndex];
        return string.Equals(Uri.UnescapeDataString(name), PageQueryParameter, StringComparison.Ordinal);
    }

    private static PaginationEntry CreatePageEntry(PaginationEntryKind kind, PaginationModel model, int pageNumber, bool isCurrent)
    {
        return new PaginationEntry(kind, pageNumber, BuildPageUrl(model.BaseUrl, pageNumber), isCurrent);
    }

    private static PaginationEntry CreateEllipsis()
    {
        return new PaginationEntry(PaginationEntryKind.Ellipsis, 0, null, false);
    }
}
