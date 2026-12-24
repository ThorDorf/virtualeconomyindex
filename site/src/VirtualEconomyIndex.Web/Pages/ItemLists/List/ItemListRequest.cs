using Microsoft.Extensions.Primitives;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Seo.QueryParameters;

namespace VirtualEconomyIndex.Web.Pages.ItemLists.List;

/// <summary>The parsed query parameters of one list page (convention W6 of <c>docs/tasks/WEB-pages.md</c>).</summary>
/// <param name="PageNumber">The page, from 1.</param>
/// <param name="Sort">The chosen order.</param>
/// <param name="ShowAllColumns">True for <c>columns=all</c>.</param>
/// <param name="Filter">The filter of the query.</param>
/// <param name="FilterValues">The submitted filter values by parameter name, without empty ones.</param>
/// <param name="Filters">The filters offered on this category.</param>
public sealed record ItemListRequest(
    int PageNumber,
    ItemListSortChoice Sort,
    bool ShowAllColumns,
    ItemListFilter Filter,
    IReadOnlyDictionary<string, string> FilterValues,
    IReadOnlyList<IItemListFilterDefinition> Filters)
{
    public bool IsFiltered => FilterValues.Count > 0;

    /// <summary>
    /// The request, or <c>null</c> when a known parameter is repeated or has a value outside its allowed set (the page
    /// answers 404). An empty value, as a submitted form sends it, is the same as none; unknown parameters are ignored.
    /// </summary>
    public static ItemListRequest? Parse(IQueryCollection query, string categoryPath, IEnumerable<IItemListFilterDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(categoryPath);
        ArgumentNullException.ThrowIfNull(definitions);

        if (!PageNumberParser.TryParse(query, out var pageNumber)
            || !TryRead(query, DataTableUrlBuilder.SortParameter, out var sort)
            || !TryRead(query, DataTableUrlBuilder.DirectionParameter, out var direction)
            || !TryRead(query, DataTableUrlBuilder.ColumnsParameter, out var columns)
            || (columns is not null && columns != DataTableUrlBuilder.AllColumnsValue)
            || ItemListSortChoice.Find(sort, direction) is not { } choice)
        {
            return null;
        }

        var filters = definitions.Where(definition => definition.AppliesTo(categoryPath)).OrderBy(definition => definition.Order).ToList();
        var filter = new ItemListFilter(null, null, null);
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var definition in filters)
        {
            if (!TryRead(query, definition.ParameterName, out var value))
            {
                return null;
            }

            if (value is null)
            {
                continue;
            }

            if (!definition.TryApply(value, filter, out filter))
            {
                return null;
            }

            values[definition.ParameterName] = value;
        }

        return new ItemListRequest(pageNumber, choice, columns is not null, filter, values, filters);
    }

    /// <summary>The same request with one filter chosen, or taken away with null, from the first page on. The value is one the filter accepts.</summary>
    public ItemListRequest With(string parameterName, string? value)
    {
        var values = new Dictionary<string, string>(FilterValues, StringComparer.Ordinal);
        values.Remove(parameterName);
        if (value is not null)
        {
            values[parameterName] = value;
        }

        var filter = new ItemListFilter(null, null, null);
        foreach (var definition in Filters)
        {
            if (values.TryGetValue(definition.ParameterName, out var chosen))
            {
                definition.TryApply(chosen, filter, out filter);
            }
        }

        return this with { PageNumber = 1, Filter = filter, FilterValues = values };
    }

    /// <summary>The same request without any filter.</summary>
    public ItemListRequest WithoutFilters() => this with
    {
        PageNumber = 1,
        Filter = new ItemListFilter(null, null, null),
        FilterValues = new Dictionary<string, string>(StringComparer.Ordinal),
    };

    /// <summary>
    /// The path with the filters, the given order and <c>columns</c>, without a page number. The default order is left out,
    /// so with no filter this is the bare path.
    /// </summary>
    public string BuildUrl(string barePath, ItemListSortChoice sort)
    {
        ArgumentNullException.ThrowIfNull(barePath);
        ArgumentNullException.ThrowIfNull(sort);

        var parameters = FilterValues.Select(pair => KeyValuePair.Create(pair.Key, (string?)pair.Value)).ToList();
        if (sort != ItemListSortChoice.Default)
        {
            parameters.Add(KeyValuePair.Create(DataTableUrlBuilder.SortParameter, (string?)sort.Sort));
            parameters.Add(KeyValuePair.Create(DataTableUrlBuilder.DirectionParameter, (string?)sort.Direction));
        }

        if (ShowAllColumns)
        {
            parameters.Add(KeyValuePair.Create(DataTableUrlBuilder.ColumnsParameter, (string?)DataTableUrlBuilder.AllColumnsValue));
        }

        var written = QueryStringWriter.Write(parameters);
        return written.Length == 0 ? barePath : barePath + "?" + written;
    }

    private static bool TryRead(IQueryCollection query, string name, out string? value)
    {
        value = null;
        if (!query.TryGetValue(name, out StringValues values))
        {
            return true;
        }

        if (values.Count != 1)
        {
            return false;
        }

        value = string.IsNullOrEmpty(values[0]) ? null : values[0];
        return true;
    }
}
