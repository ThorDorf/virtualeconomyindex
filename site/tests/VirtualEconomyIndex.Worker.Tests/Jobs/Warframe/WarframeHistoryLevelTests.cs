using Microsoft.Extensions.Configuration;
using VirtualEconomyIndex.Domain.SourceHistory;
using VirtualEconomyIndex.Worker.Jobs.HistoryBackcastJob;

namespace VirtualEconomyIndex.Worker.Tests.Jobs.Warframe;

/// <summary>
/// The imported days of Warframe are averages of closed trades and our own price is the lowest sell offer, 11 to 29 percent lower on
/// 21 December 2026. Without a rule every graph would fall on the day our own closes begin.
/// </summary>
public sealed class WarframeHistoryLevelTests
{
    private const string SourceName = "RelicsRun";

    [Fact]
    public void The_imported_days_meet_our_own_first_close()
    {
        var configuration = new ConfigurationBuilder()
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.HistoryBackcastJob.json"))
            .AddJsonFile(Path.Combine(AppContext.BaseDirectory, "Configuration", "Worker.Warframe.json"))
            .Build();
        var options = configuration.GetSection(HistoryBackcastJobOptions.SectionName).Get<HistoryBackcastJobOptions>()!;
        var firstDay = new DateOnly(2026, 12, 10);
        var points = Enumerable.Range(0, 12).Select(day =>
            new BackcastSourcePoint(1, SourceName, firstDay.AddDays(day), SourcePriceKind.AverageSale, 21m, SourcePriceDaily.GameCurrencyCode, 38));
        var rates = new Dictionary<string, IReadOnlyList<(DateOnly Date, decimal UnitsPerUnitedStatesDollar)>> { [SourcePriceDaily.GameCurrencyCode] = [] };
        var close = new FirstOwnClose(firstDay.AddDays(11), 15m);

        var days = HistoryBackcastSeries.Create(1, points, close, close.Day.AddDays(1), rates, options, out _);

        Assert.Equal(Enumerable.Repeat(15m, 11), days.Select(day => day.Price));
    }
}
