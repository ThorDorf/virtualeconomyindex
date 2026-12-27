using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.DataTable;

namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>The order and the choices of the list in its address: <c>?type=knives&amp;from=100&amp;below=1000&amp;week=up&amp;sort=name</c>.</summary>
public static class AllItemsAddress
{
    private const string TypeParameter = "type";
    private const string FromParameter = "from";
    private const string BelowParameter = "below";
    private const string WeekParameter = "week";
    private const string UpValue = "up";
    private const string DownValue = "down";
    private const string NameSort = "name";
    private const string PriceAscendingSort = "price-low";
    private const int HighestPower = 15;

    /// <summary>Reads the address. False when it says something this page never links to, so that no two addresses show the same list.</summary>
    public static bool TryRead(IQueryCollection query, out AllItemsSort order, out AllItemsFilter filter)
    {
        ArgumentNullException.ThrowIfNull(query);
        filter = AllItemsFilter.None;
        AllItemsSort? readOrder = query[DataTableUrlBuilder.SortParameter].ToString() switch
        {
            "" => AllItemsSort.PriceDescending,
            NameSort => AllItemsSort.Name,
            PriceAscendingSort => AllItemsSort.PriceAscending,
            _ => null,
        };
        order = readOrder ?? AllItemsSort.PriceDescending;
        AllItemsWeek? week = query[WeekParameter].ToString() switch { UpValue => AllItemsWeek.Up, DownValue => AllItemsWeek.Down, _ => null };
        if (readOrder is null
            || (week is null && query.ContainsKey(WeekParameter))
            || !TryReadPrice(query, FromParameter, out var from)
            || !TryReadPrice(query, BelowParameter, out var below)
            || below <= from)
        {
            return false;
        }

        var category = query[TypeParameter].ToString();
        filter = new AllItemsFilter(category.Length == 0 ? null : category, from, below, week);
        return true;
    }

    public static string Write(string barePath, AllItemsSort order, AllItemsFilter filter)
    {
        ArgumentNullException.ThrowIfNull(filter);
        var parameters = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            [TypeParameter] = filter.CategoryPath,
            [FromParameter] = filter.FromPrice?.ToString(CultureInfo.InvariantCulture),
            [BelowParameter] = filter.BelowPrice?.ToString(CultureInfo.InvariantCulture),
            [WeekParameter] = filter.Week switch { AllItemsWeek.Up => UpValue, AllItemsWeek.Down => DownValue, _ => null },
            [DataTableUrlBuilder.SortParameter] = order switch { AllItemsSort.Name => NameSort, AllItemsSort.PriceAscending => PriceAscendingSort, _ => null },
        };
        return QueryHelpers.AddQueryString(barePath, parameters.Where(parameter => parameter.Value is not null));
    }

    /// <summary>10 to the given power.</summary>
    public static decimal PowerOfTen(int power)
    {
        var amount = 1m;
        for (; power > 0; power--)
        {
            amount *= 10m;
        }

        return amount;
    }

    /// <summary>Only the powers of ten that the page offers itself are read.</summary>
    private static bool TryReadPrice(IQueryCollection query, string parameter, out decimal? price)
    {
        price = null;
        if (!query.TryGetValue(parameter, out var values))
        {
            return true;
        }

        var text = values.ToString();
        for (var power = 0; power <= HighestPower; power++)
        {
            var amount = PowerOfTen(power);
            if (text == amount.ToString(CultureInfo.InvariantCulture))
            {
                price = amount;
                return true;
            }
        }

        return false;
    }
}
