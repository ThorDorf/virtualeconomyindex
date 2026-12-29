using System.Globalization;

namespace VirtualEconomyIndex.Web.Pages.Roblox;

/// <summary>The line of the monthly sales. A month without a sale leaves its place empty, so that time runs evenly.</summary>
public sealed record RobloxSalesGraph(string LinePoints, string FirstMonth, string LastMonth, string LastPrice, string Lowest, string Highest)
{
    public const int Width = 800;
    public const int Height = 200;

    private const int MinimumMonths = 4;
    private const int Padding = 4;
    private const int MonthsPerYear = 12;

    public static RobloxSalesGraph? Create(IReadOnlyList<RobloxSalesMonth> sales)
    {
        ArgumentNullException.ThrowIfNull(sales);
        if (sales.Count < MinimumMonths)
        {
            return null;
        }

        var (low, high) = (sales.Min(month => month.Price), sales.Max(month => month.Price));
        var (first, last) = (NumberOf(sales[0]), NumberOf(sales[^1]));
        var points = string.Join(' ', sales.Select(month =>
        {
            var x = Padding + ((decimal)(NumberOf(month) - first) / (last - first) * (Width - (2 * Padding)));
            var y = high == low ? Height / 2m : Padding + ((decimal)(high - month.Price) / (high - low) * (Height - (2 * Padding)));
            return string.Create(CultureInfo.InvariantCulture, $"{x:0.#},{y:0.#}");
        }));
        return new RobloxSalesGraph(points, NameOf(sales[0]), NameOf(sales[^1]), RobloxItem.Robux(sales[^1].Price), RobloxItem.Robux(low), RobloxItem.Robux(high));
    }

    private static int NumberOf(RobloxSalesMonth month) => (month.Year * MonthsPerYear) + month.Month;

    private static string NameOf(RobloxSalesMonth month) => new DateOnly(month.Year, month.Month, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);
}
