using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Calculators.PlayerExchange;
using VirtualEconomyIndex.Web.Components.Formatting;

namespace VirtualEconomyIndex.Web.Pages.Items.LastingFlips;

/// <summary>The model of <c>_FlipHours.cshtml</c>: a bar for every hour, up for a profit and down for a loss.</summary>
/// <param name="Bars">Oldest first; an hour without a bar had no trades on one side.</param>
/// <param name="ZeroLine">Where neither a profit nor a loss is, from the top.</param>
public sealed record FlipHours(IReadOnlyList<FlipHourBar> Bars, string ZeroLine)
{
    public const int Height = 100;

    /// <summary>The smallest bar that can still be seen.</summary>
    private const decimal MinimumLength = 8m;

    public static FlipHours Of(FlipRecord record, DateTime endUtc, IDisplayFormatter formatter)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(formatter);
        var profits = record.HourlyProfits;
        var highest = Math.Max(0m, profits.Max() ?? 0m);
        var lowest = Math.Min(0m, profits.Min() ?? 0m);
        var range = highest - lowest;

        // Room for the smallest bar on a side that has one.
        var zero = range == 0m ? Height / 2m : Math.Clamp(highest / range * Height, highest > 0m ? MinimumLength : 0m, lowest < 0m ? Height - MinimumLength : Height);
        var bars = new List<FlipHourBar>();
        for (var hour = 0; hour < profits.Count; hour++)
        {
            if (profits[hour] is not { } profit)
            {
                continue;
            }

            var room = profit > 0m ? zero : Height - zero;
            var largest = profit > 0m ? highest : -lowest;
            var length = largest == 0m ? 0m : Math.Max(MinimumLength, Math.Abs(profit) / largest * room);
            var start = endUtc.AddHours(hour - profits.Count);
            bars.Add(new FlipHourBar(
                hour,
                Number(profit > 0m ? zero - length : zero),
                Number(length),
                profit > 0m,
                string.Create(CultureInfo.InvariantCulture, $"{start:HH:mm} UTC: {formatter.FormatSignedAmount(profit)}")));
        }

        return new FlipHours(bars, Number(zero));
    }

    private static string Number(decimal value) => value.ToString("0.##", CultureInfo.InvariantCulture);
}

/// <summary>One hour; the text is what a pointer on it shows.</summary>
public sealed record FlipHourBar(int Hour, string Top, string Length, bool IsProfit, string Text);
