using System.Globalization;
using System.Text;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Pages.PriceHistory;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.Spells;

/// <summary>Builds the section with the cost of an hour of casting. Every amount is a monthly average, so one odd day does not decide the change over the year.</summary>
public sealed class SpellCostsBuilder(RuneMonthsStore store, IOptions<SpellCostOptions> options, IOptions<PriceHistoryOptions> sources)
{
    private const decimal Million = 1_000_000m;

    /// <summary>The distance between two amounts beside the graph, in millions.</summary>
    private const decimal TickStep = 0.5m;

    /// <summary>The section, or null for another list and while a spell of the graph has no price of now and a year ago.</summary>
    public async Task<SpellCostsContent?> BuildAsync(string gameSlug, string listSlug, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (gameSlug != settings.GameSlug || listSlug != settings.ListSlug || await store.ReadAsync(cancellationToken) is not { } prices)
        {
            return null;
        }

        var costs = settings.Spells.Select(spell => SpellCostCalculator.CostOf(spell, prices)).ToList();
        if (costs.Any(cost => cost is null))
        {
            return null;
        }

        var charted = costs.Take(settings.ChartSpellCount).Select(cost => cost!).ToList();
        var months = charted[0].Months;
        var lastMonth = months[^1].Month;
        var top = (Math.Floor(charted.SelectMany(cost => cost.Months).Max(month => InMillions(month.Cost)) / TickStep) + 1m) * TickStep;
        return new SpellCostsContent(
            [.. settings.Spells.Zip(costs, (spell, cost) => new SpellCostRow(
                spell.Name,
                string.Join(", ", spell.Runes.Select(rune => string.Create(CultureInfo.InvariantCulture, $"{rune.Count}\u00a0{ShortName(rune.Name)}"))),
                Print(InMillions(cost!.Now)),
                Print(InMillions(cost.YearAgo)),
                cost.Now.ToString("N0", CultureInfo.InvariantCulture),
                cost.ChangePercent.ToString("+0;\u22120;0", CultureInfo.InvariantCulture) + "%"))],
            [.. charted.Select((cost, index) => new ChartSeriesPath(PathOf(cost, months[0].Month, lastMonth, top), null, index + SvgChartRenderer.MinimumSlot))],
            [.. Enumerable.Range(0, (int)(top / TickStep)).Select(step => new ChartTick(step == 0 ? "0" : Print(step * TickStep), 100m - (step * TickStep / top * 100m)))],
            [.. months.Where(month => month.Month.Month == 1).Select(month => new ChartTick(month.Month.Year.ToString(CultureInfo.InvariantCulture), Position(month.Month, months[0].Month, lastMonth)))],
            new SpellCostMark(
                Print(InMillions(charted[0].YearAgo)) + ", " + lastMonth.AddYears(-1).ToString("MMM yyyy", CultureInfo.InvariantCulture),
                Position(lastMonth.AddYears(-1), months[0].Month, lastMonth),
                (1m - (InMillions(charted[0].YearAgo) / top)) * 100m),
            MonthName(lastMonth),
            MonthName(lastMonth.AddYears(-1)),
            settings.CastsPerHour,
            sources.Value.Games[gameSlug].SourceUrl);
    }

    /// <summary>"Death rune" as "death": the table is about runes only.</summary>
    private static string ShortName(string rune) => rune.Replace(" rune", string.Empty, StringComparison.Ordinal).ToLowerInvariant();

    private static string Print(decimal millions) => millions.ToString("0.0", CultureInfo.InvariantCulture) + "M";

    private static string MonthName(DateOnly month) => month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>The place of a month in the graph, in percent from the left.</summary>
    private static decimal Position(DateOnly month, DateOnly first, DateOnly last) =>
        MonthsBetween(first, month) * 100m / Math.Max(1, MonthsBetween(first, last));

    private static int MonthsBetween(DateOnly first, DateOnly last) => ((last.Year - first.Year) * 12) + last.Month - first.Month;

    private decimal InMillions(decimal castCost) => castCost * options.Value.CastsPerHour / Million;

    private string PathOf(SpellCost cost, DateOnly first, DateOnly last, decimal top)
    {
        var path = new StringBuilder();
        foreach (var (month, amount) in cost.Months)
        {
            path.Append(path.Length == 0 ? 'M' : 'L')
                .Append((Position(month, first, last) * SvgChartRenderer.ViewBoxWidth / 100m).ToString("0.#", CultureInfo.InvariantCulture))
                .Append(',')
                .Append(((1m - (InMillions(amount) / top)) * SvgChartRenderer.ViewBoxHeight).ToString("0.#", CultureInfo.InvariantCulture));
        }

        return path.ToString();
    }
}
