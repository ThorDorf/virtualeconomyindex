using System.Globalization;

namespace VirtualEconomyIndex.Web.Pages.LeftTheArmory;

/// <summary>The weekly prices of an item as an SVG shape that is stretched to its box, with the places of its marks in percent.</summary>
public sealed class ArmoryGraph
{
    public const int Width = 1000;
    public const int Height = 300;
    private const int Margin = 14;

    /// <summary>A highest price less than this many times the others is no story of its own.</summary>
    private const decimal PeakFactor = 1.3m;

    public ArmoryGraph(ArmoryItem item, DateOnly left)
    {
        ArgumentNullException.ThrowIfNull(item);
        var (low, high) = (item.Weeks.Min(), item.Weeks.Max());
        double Top(decimal price) => high == low ? Height / 2d : Margin + ((double)((high - Math.Clamp(price, low, high)) / (high - low)) * (Height - (2 * Margin)));
        double Across(double week) => Width * week / Math.Max(1, item.Weeks.Count - 1);

        Points = string.Join(' ', item.Weeks.Select((price, week) => string.Create(CultureInfo.InvariantCulture, $"{Across(week):0.#},{Top(price):0.#}")));
        var leavingWeek = Math.Clamp((left.DayNumber - item.FirstWeek.DayNumber) / 7d, 0, item.Weeks.Count - 1);
        var before = item.Weeks[(int)leavingWeek];
        var after = item.Weeks[Math.Min((int)leavingWeek + 1, item.Weeks.Count - 1)];
        Leaving = MarkAt(Across(leavingWeek), Top(before + ((after - before) * (decimal)(leavingWeek % 1))), item.Leaving);
        Now = MarkAt(Width, Top(item.Weeks[^1]), item.Now);
        IsLeavingLate = Across(leavingWeek) > Width / 2d;
        NowLabelTop = Percent(item.Weeks.TakeLast(Math.Max(1, item.Weeks.Count / 6)).Min(Top) / Height);
        var peakWeek = Enumerable.Range(0, item.Weeks.Count).Where(week => week > leavingWeek).DefaultIfEmpty(item.Weeks.Count - 1).MaxBy(week => item.Weeks[week]);
        var peak = item.Weeks[peakWeek];
        Peak = peak >= item.Leaving * PeakFactor && peak >= item.Now * PeakFactor ? MarkAt(Across(peakWeek), Top(peak), peak) : null;
    }

    public string Points { get; }

    public ArmoryGraphMark Leaving { get; }

    /// <summary>The highest week after the item left, where it stands out.</summary>
    public ArmoryGraphMark? Peak { get; }

    public ArmoryGraphMark Now { get; }

    /// <summary>Its label then stands to the left of the line, where there is room.</summary>
    public bool IsLeavingLate { get; }

    /// <summary>Above the line everywhere that the label of the last price reaches.</summary>
    public string NowLabelTop { get; }

    private static ArmoryGraphMark MarkAt(double across, double top, decimal price) => new(Percent(across / Width), Percent(top / Height), price);

    private static string Percent(double share) => (share * 100).ToString("0.#", CultureInfo.InvariantCulture) + "%";
}

/// <summary>A dot on the line and its price.</summary>
public sealed record ArmoryGraphMark(string Left, string Top, decimal Price);
