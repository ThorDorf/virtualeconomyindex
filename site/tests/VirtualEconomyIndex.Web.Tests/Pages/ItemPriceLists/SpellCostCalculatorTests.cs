using VirtualEconomyIndex.Ingestion.History.Contract;
using VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemPriceLists;

[Trait("Category", "Unit")]
public sealed class SpellCostCalculatorTests
{
    [Fact]
    public void CastCostsTheMonthlyAverageOfItsRunesAndIsComparedWithTheSameMonthAYearEarlier()
    {
        var spell = new SpellOptions { Name = "Spell" };
        spell.Runes.Add(new SpellRuneOptions { Name = "Death rune", Count = 4 });
        spell.Runes.Add(new SpellRuneOptions { Name = "Water rune", Count = 6 });
        var prices = new RuneMonths(DateTime.UnixEpoch, new Dictionary<string, IReadOnlyDictionary<DateOnly, decimal>>
        {
            ["Death rune"] = Months((2025, 12, 1, 90m), (2025, 12, 31, 110m), (2026, 11, 5, 500m), (2026, 12, 1, 200m), (2026, 12, 2, 220m)),
            ["Water rune"] = Months((2025, 12, 1, 5m), (2026, 11, 5, 5m), (2026, 12, 1, 5m)),
        });

        var cost = SpellCostCalculator.CostOf(spell, prices);

        Assert.NotNull(cost);
        Assert.Equal(430m, cost.YearAgo);
        Assert.Equal(870m, cost.Now);
        Assert.Equal(3, cost.Months.Count);
    }

    [Fact]
    public void SpellWithoutPricesOfAYearAgoIsLeftOut()
    {
        var spell = new SpellOptions { Name = "Spell" };
        spell.Runes.Add(new SpellRuneOptions { Name = "Death rune", Count = 4 });
        var prices = new RuneMonths(DateTime.UnixEpoch, new Dictionary<string, IReadOnlyDictionary<DateOnly, decimal>>
        {
            ["Death rune"] = Months((2026, 11, 1, 200m), (2026, 12, 1, 200m)),
        });

        Assert.Null(SpellCostCalculator.CostOf(spell, prices));
    }

    private static IReadOnlyDictionary<DateOnly, decimal> Months(params (int Year, int Month, int Day, decimal Price)[] days) =>
        SpellCostCalculator.MonthsOf([.. days.Select(day => new SourceDailyPoint(new DateOnly(day.Year, day.Month, day.Day), "Guide", day.Price, "GP", null))], new DateOnly(2022, 1, 1));
}
