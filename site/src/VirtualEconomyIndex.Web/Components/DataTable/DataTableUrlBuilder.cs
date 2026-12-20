using System.Globalization;

namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>
/// Builds the links of a data table from the current path and query string (decision URL-4). The class is pure: it reads
/// no request. Every parameter it does not own (filters) is kept in its original order and encoding. When the query
/// that remains is empty the result is the bare path, with no question mark.
/// </summary>
public static class DataTableUrlBuilder
{
    /// <summary>The query parameter that names the sorted column.</summary>
    public const string SortParameter = "sort";

    /// <summary>The query parameter that holds the sort direction.</summary>
    public const string DirectionParameter = "direction";

    /// <summary>The query parameter that asks for every column.</summary>
    public const string ColumnsParameter = "columns";

    /// <summary>The value of <see cref="ColumnsParameter"/> that shows every column.</summary>
    public const string AllColumnsValue = "all";

    /// <summary>The paging parameter; a new sort order starts again on page 1, so sort links drop it.</summary>
    private const string PageParameter = "page";

    /// <summary>The value of the <c>direction</c> parameter: <c>ascending</c> or <c>descending</c>.</summary>
    public static string DirectionValue(SortDirection direction) => direction switch
    {
        SortDirection.Ascending => "ascending",
        SortDirection.Descending => "descending",
        _ => throw new ArgumentOutOfRangeException(nameof(direction), direction, "Unknown sort direction."),
    };

    /// <summary>
    /// The direction a heading link asks for: the opposite of the current direction when the column is the sorted one,
    /// ascending otherwise.
    /// </summary>
    public static SortDirection NextDirection(SortState? current, string columnKey)
    {
        var isSorted = current is not null && string.Equals(current.Key, columnKey, StringComparison.Ordinal);
        return isSorted && current!.Direction == SortDirection.Ascending ? SortDirection.Descending : SortDirection.Ascending;
    }

    /// <summary>The link that sorts by <paramref name="columnKey"/> in <paramref name="direction"/>; paging and the columns choice are kept or dropped as described on the class.</summary>
    public static string BuildSortUrl(string path, string? query, string columnKey, SortDirection direction)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(columnKey);

        return Build(
            path,
            query,
            [SortParameter, DirectionParameter, PageParameter],
            [
                (SortParameter, columnKey),
                (DirectionParameter, DirectionValue(direction)),
            ]);
    }

    /// <summary>The link that shows every column (<c>columns=all</c>); the sort and the filters stay.</summary>
    public static string BuildAllColumnsUrl(string path, string? query) =>
        Build(path, query, [ColumnsParameter], [(ColumnsParameter, AllColumnsValue)]);

    /// <summary>The link that returns to the priority columns: <c>columns</c> removed, everything else kept.</summary>
    public static string BuildFewerColumnsUrl(string path, string? query) =>
        Build(path, query, [ColumnsParameter], []);

    /// <summary>The bare form: the path alone, with no sort, direction, columns, filters or page.</summary>
    public static string BuildBareUrl(string path)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);
        return path;
    }

    private static string Build(
        string path,
        string? query,
        string[] removedParameters,
        (string Name, string Value)[] addedParameters)
    {
        ArgumentException.ThrowIfNullOrEmpty(path);

        var pairs = new List<string>();
        var trimmed = string.IsNullOrEmpty(query) ? string.Empty : query.TrimStart('?');
        foreach (var pair in trimmed.Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf('=', StringComparison.Ordinal);
            var rawName = separator < 0 ? pair : pair[..separator];
            var name = Uri.UnescapeDataString(rawName.Replace('+', ' '));
            if (!removedParameters.Contains(name, StringComparer.Ordinal))
            {
                pairs.Add(pair);
            }
        }

        foreach (var (name, value) in addedParameters)
        {
            pairs.Add(string.Create(CultureInfo.InvariantCulture, $"{Uri.EscapeDataString(name)}={Uri.EscapeDataString(value)}"));
        }

        return pairs.Count == 0 ? path : path + "?" + string.Join('&', pairs);
    }
}
