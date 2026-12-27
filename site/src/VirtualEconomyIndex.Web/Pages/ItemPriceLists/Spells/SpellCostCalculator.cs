using VirtualEconomyIndex.Ingestion.History.Contract;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>The sums behind the cost of a spell.</summary>
public static class SpellCostCalculator
{
    /// <summary>The average price of each month, by its first day.</summary>
    public static IReadOnlyDictionary<DateOnly, decimal> MonthsOf(IReadOnlyList<SourceDailyPoint> days, DateOnly firstMonth) => days
        .Where(day => day.Date >= firstMonth && day.Price > 0m)
        .GroupBy(day => new DateOnly(day.Date.Year, day.Date.Month, 1))
        .ToDictionary(month => month.Key, month => month.Average(day => day.Price));

    /// <summary>The cost of a cast over the months in which every rune has a price; null when the last month or the one a year earlier is missing.</summary>
    public static SpellCost? CostOf(SpellOptions spell, RuneMonths prices)
    {
        ArgumentNullException.ThrowIfNull(spell);
        ArgumentNullException.ThrowIfNull(prices);
        if (spell.Runes.Any(rune => !prices.Months.ContainsKey(rune.Name)))
        {
            return null;
        }

        var months = prices.Months[spell.Runes[0].Name].Keys
            .Where(month => spell.Runes.All(rune => prices.Months[rune.Name].ContainsKey(month)))
            .Order()
            .Select(month => (Month: month, Cost: spell.Runes.Sum(rune => rune.Count * prices.Months[rune.Name][month])))
            .ToList();
        if (months.Count == 0)
        {
            return null;
        }

        var now = months[^1];
        var yearAgo = months.FirstOrDefault(month => month.Month == now.Month.AddYears(-1));
        return yearAgo.Cost > 0m ? new SpellCost(spell.Name, months, now.Cost, yearAgo.Cost) : null;
    }
}
