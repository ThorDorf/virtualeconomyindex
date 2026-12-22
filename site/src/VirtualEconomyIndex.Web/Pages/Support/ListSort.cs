using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Primitives;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Seo.QueryParameters;

namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>One order a list page offers: the <c>sort</c> and <c>direction</c> values and the resource key of its text.</summary>
public sealed record SortChoice(string Sort, string Direction, string LabelKey);

/// <summary>
/// The parsed <c>sort</c>, <c>direction</c> and <c>columns</c> parameters of a list page (decision URL-4). The first of the
/// offered choices is the order of the bare URL.
/// </summary>
public sealed record ListSort(IReadOnlyList<SortChoice> Choices, SortChoice Current, bool ShowAllColumns)
{
    private const string NoFollow = "nofollow";

    /// <summary>The request, or <c>null</c> when a parameter is repeated or names no offered value (the page answers 404).</summary>
    public static ListSort? Parse(IQueryCollection query, IReadOnlyList<SortChoice> choices)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(choices);

        if (!TryRead(query, DataTableUrlBuilder.SortParameter, out var sort)
            || !TryRead(query, DataTableUrlBuilder.DirectionParameter, out var direction)
            || !TryRead(query, DataTableUrlBuilder.ColumnsParameter, out var columns)
            || (columns is not null && columns != DataTableUrlBuilder.AllColumnsValue))
        {
            return null;
        }

        var name = sort ?? choices[0].Sort;
        var current = choices.FirstOrDefault(choice => string.Equals(choice.Sort, name, StringComparison.Ordinal)
            && (direction is null || string.Equals(choice.Direction, direction, StringComparison.Ordinal)));
        return current is null ? null : new ListSort(choices, current, columns is not null);
    }

    /// <summary>The path with the given order, keeping <c>columns</c> and dropping the page number.</summary>
    public string BuildPath(string barePath, SortChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        var parameters = new List<KeyValuePair<string, string?>>();
        if (choice != Choices[0])
        {
            parameters.Add(KeyValuePair.Create(DataTableUrlBuilder.SortParameter, (string?)choice.Sort));
            parameters.Add(KeyValuePair.Create(DataTableUrlBuilder.DirectionParameter, (string?)choice.Direction));
        }

        if (ShowAllColumns)
        {
            parameters.Add(KeyValuePair.Create(DataTableUrlBuilder.ColumnsParameter, (string?)DataTableUrlBuilder.AllColumnsValue));
        }

        var written = QueryStringWriter.Write(parameters);
        return written.Length == 0 ? barePath : barePath + "?" + written;
    }

    /// <summary>Every offered order as a link.</summary>
    public IReadOnlyList<ChoiceItem> BuildSortChoices(string barePath, IStringLocalizer text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Choices.Select(choice => new ChoiceItem(text[choice.LabelKey].Value, BuildPath(barePath, choice), choice == Current, NoFollow)).ToList();
    }

    /// <summary>The list as pictures or as a table with every figure, in the current order.</summary>
    public IReadOnlyList<ChoiceItem> BuildViewChoices(string barePath, IStringLocalizer text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return
        [
            new ChoiceItem(text["ViewPictures"].Value, (this with { ShowAllColumns = false }).BuildPath(barePath, Current), !ShowAllColumns, NoFollow),
            new ChoiceItem(text["ViewTable"].Value, (this with { ShowAllColumns = true }).BuildPath(barePath, Current), ShowAllColumns, NoFollow),
        ];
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
