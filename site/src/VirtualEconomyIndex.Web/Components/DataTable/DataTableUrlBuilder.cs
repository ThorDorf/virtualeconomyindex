using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;

namespace VirtualEconomyIndex.Web.Components.DataTable;

/// <summary>
/// Builds the sort and "Show all columns" links of a table from the current path and query (decision URL-4). Pure:
/// the parameters a link does not set are kept in their order, and removing <c>sort</c>, <c>direction</c> or <c>columns</c>
/// gives the bare form of the URL.
/// </summary>
public static class DataTableUrlBuilder
{
    public const string SortParameter = "sort";
    public const string DirectionParameter = "direction";
    public const string ColumnsParameter = "columns";
    public const string AllColumnsValue = "all";
    public const string AscendingValue = "ascending";
    public const string DescendingValue = "descending";

    /// <summary>The URL value of <paramref name="direction"/>.</summary>
    public static string DirectionValue(SortDirection direction) =>
        direction == SortDirection.Descending ? DescendingValue : AscendingValue;

    /// <summary>
    /// The link of a sortable header: the active column toggles its direction, any other column sorts ascending, or descending when <paramref name="descendingFirst"/> is true.
    /// </summary>
    public static string SortUrl(string path, QueryString query, string columnKey, SortState? current, bool descendingFirst = false)
    {
        ArgumentException.ThrowIfNullOrEmpty(columnKey);

        var first = descendingFirst ? SortDirection.Descending : SortDirection.Ascending;
        var second = descendingFirst ? SortDirection.Ascending : SortDirection.Descending;
        var direction = current is not null && string.Equals(current.Key, columnKey, StringComparison.Ordinal) && current.Direction == first
            ? second
            : first;

        return Build(path, query, [SortParameter, DirectionParameter], [(SortParameter, columnKey), (DirectionParameter, DirectionValue(direction))]);
    }

    /// <summary>The "Show all columns" link: the current URL with <c>columns=all</c>, at the table itself and not at the top of the page.</summary>
    public static string AllColumnsUrl(string path, QueryString query, string tableIdentifier) =>
        Build(path, query, [ColumnsParameter], [(ColumnsParameter, AllColumnsValue)]) + "#" + tableIdentifier;

    /// <summary>The current URL without <c>sort</c>, <c>direction</c> and <c>columns</c>.</summary>
    public static string BareUrl(string path, QueryString query) =>
        Build(path, query, [SortParameter, DirectionParameter, ColumnsParameter], []);

    private static string Build(
        string path,
        QueryString query,
        IReadOnlyCollection<string> removedNames,
        IReadOnlyList<(string Name, string Value)> additions)
    {
        ArgumentNullException.ThrowIfNull(path);

        var kept = new List<KeyValuePair<string, StringValues>>();
        foreach (var pair in QueryHelpers.ParseQuery(query.Value))
        {
            if (removedNames.Contains(pair.Key, StringComparer.Ordinal))
            {
                continue;
            }

            kept.Add(pair);
        }

        var parameters = new List<KeyValuePair<string, string?>>();
        foreach (var pair in kept)
        {
            foreach (var value in pair.Value)
            {
                parameters.Add(new KeyValuePair<string, string?>(pair.Key, value));
            }
        }

        foreach (var (name, value) in additions)
        {
            parameters.Add(new KeyValuePair<string, string?>(name, value));
        }

        return parameters.Count == 0 ? path : QueryHelpers.AddQueryString(path, parameters);
    }
}
