using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using VirtualEconomyIndex.Web.Components.Stage;

namespace VirtualEconomyIndex.Web.Pages.Items.Analytics;

/// <summary>One line of a plot: its values in the order of the days, and the name of its style.</summary>
public sealed record PlotLine(string Style, IReadOnlyList<double> Values, IReadOnlyList<bool>? IsRead = null);

/// <summary>A text at a point of a plot.</summary>
public sealed record PlotMark(int Index, double Value, string Text, bool IsAbove, string Style = "");

/// <summary>One upright bar: its name, its value, the text on it and what it says when it is touched.</summary>
public sealed record PlotBar(string Name, double Value, string? Text, string Reading, bool IsLit = false, string? Style = null);

/// <summary>
/// Draws the charts of the analytics page as SVG on the server, so that they stand there without a script. Places across are percentages, and
/// texts are never stretched: a chart is as wide as its place on a phone and on a computer. No style attributes, they are blocked.
/// </summary>
public sealed class AnalyticsDrawing(StageNumberFormat format)
{
    private const double Thousand = 1e3;
    private const double Million = 1e6;
    private const double Billion = 1e9;
    private const double Trillion = 1e12;
    private const double CopperPerGold = 1e4;

    /// <summary>The room above the highest and below the lowest point, as a share of the height.</summary>
    private const double Edge = 0.1;

    /// <summary>A text this close to a side, in percent, starts or ends at its point.</summary>
    private const double SideShare = 14;

    /// <summary>A line plot: grid, lines, points with texts. The script reads the numbers from its data attributes.</summary>
    public IHtmlContent Lines(IReadOnlyList<PlotLine> lines, DateOnly firstDay, string label, bool isPercent = false, IReadOnlyList<PlotMark>? marks = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var all = lines.SelectMany(line => line.Values).ToList();
        var (low, high) = Room(all.Min(), all.Max(), isPercent);
        var last = lines[0].Values.Count - 1;
        var html = Open("lines", low, high, firstDay, isPercent)
            .Append("<svg class=\"plot__lines\" viewBox=\"0 0 1000 1000\" preserveAspectRatio=\"none\" role=\"img\" aria-label=\"").Append(Encode(label)).Append("\">");
        foreach (var tick in Ticks(low, high))
        {
            html.Append(Text($"<path class=\"plot__grid{(isPercent && Math.Abs(tick) < 1e-9 ? " plot__grid--zero" : "")}\" d=\"M0 {Down(tick, low, high) * 10:0.#}H1000\"/>"));
        }

        if (!isPercent)
        {
            var start = Down(lines[0].Values[0], low, high) * 10;
            html.Append(Text($"<path class=\"plot__area plot__area--{lines[0].Style}\" d=\"M0 1000L{Points(lines[0].Values, low, high)}L1000 1000Z\"/><path class=\"plot__start\" d=\"M0 {start:0.#}H1000\"/>"));
        }

        // The line of the item itself lies on top.
        foreach (var line in lines.Reverse())
        {
            html.Append(Path(line, low, high));
        }

        html.Append("</svg><svg class=\"plot__texts\" aria-hidden=\"true\">");
        AppendScale(html, low, high, isPercent);
        foreach (var mark in marks ?? [])
        {
            var left = Across(mark.Index, last);
            var side = left < SideShare ? "start" : left > 100 - SideShare ? "end" : "middle";
            var top = Down(mark.Value, low, high);
            html.Append(Text($"<circle class=\"plot__point {mark.Style}\" cx=\"{left:0.##}%\" cy=\"{top:0.##}%\" r=\"5\"/><text class=\"plot__mark {mark.Style}\" x=\"{left:0.##}%\" y=\"{top:0.##}%\" dy=\"{(mark.IsAbove ? "-11" : "22")}\" text-anchor=\"{side}\">"))
                .Append(Encode(mark.Text)).Append("</text>");
        }

        html.Append("<g data-plot-reading></g></svg>");
        for (var index = 0; index < lines.Count; index++)
        {
            html.Append("<data hidden value=\"").Append(Numbers(lines[index].Values)).Append("\"></data>");
        }

        return Close(html, Dates(firstDay, last));
    }

    /// <summary>Upright bars from a line at zero, or from the foot when none is below it.</summary>
    public static IHtmlContent Bars(IReadOnlyList<PlotBar> bars, string label)
    {
        ArgumentNullException.ThrowIfNull(bars);
        const double Room = 14;
        double most = Math.Max(0, bars.Max(bar => bar.Value)), least = Math.Min(0, bars.Min(bar => bar.Value));
        var height = Math.Max(1e-9, most - least);
        var zero = Room + most / height * (100 - (least < 0 ? 2 : 1) * Room);
        var scale = (100 - (least < 0 ? 2 : 1) * Room) / height;
        var wide = 100.0 / bars.Count;
        var html = new StringBuilder("<div class=\"plot plot--bars\" data-plot=\"bars\"><svg class=\"plot__texts\" role=\"img\" aria-label=\"").Append(Encode(label)).Append("\">");
        for (var place = 0; place < bars.Count; place++)
        {
            var bar = bars[place];
            var size = Math.Max(0.5, Math.Abs(bar.Value) * scale);
            var top = bar.Value >= 0 ? zero - size : zero;
            var middle = (place + 0.5) * wide;
            html.Append(Text($"<g class=\"{bar.Style ?? (bar.Value >= 0 ? "up" : "down")}{(bar.IsLit ? " is-lit" : "")}\" data-say=\"")).Append(Encode(bar.Reading))
                .Append(Text($"\"><rect class=\"plot__touch\" x=\"{place * wide:0.##}%\" width=\"{wide:0.##}%\" height=\"100%\"/><rect x=\"{(place + 0.12) * wide:0.##}%\" y=\"{top:0.##}%\" width=\"{wide * 0.76:0.##}%\" height=\"{size:0.##}%\"/>"));
            if (bar.Text is not null)
            {
                html.Append(Text($"<text x=\"{middle:0.##}%\" y=\"{(bar.Value >= 0 ? top : top + size):0.##}%\" dy=\"{(bar.Value >= 0 ? "-7" : "17")}\" text-anchor=\"middle\">")).Append(Encode(bar.Text)).Append("</text>");
            }

            html.Append("</g>");
        }

        html.Append(Text($"<line class=\"plot__grid plot__grid--zero\" x1=\"0\" x2=\"100%\" y1=\"{zero:0.##}%\" y2=\"{zero:0.##}%\"/></svg></div>"));
        html.Append("<p class=\"plot__names\" aria-hidden=\"true\">");
        foreach (var name in bars.Select(bar => bar.Name))
        {
            html.Append("<span>").Append(Encode(name)).Append("</span>");
        }

        return new HtmlString(html.Append("</p>").ToString());
    }

    /// <summary>One day of the calendar.</summary>
    /// <param name="Date">The day.</param>
    /// <param name="Percent">Its change from the day before, or null when it was not read.</param>
    /// <param name="Reading">What it says when pointed at.</param>
    public sealed record CalendarDay(DateOnly Date, double? Percent, string Reading);

    /// <summary>Days as squares, a column for each week from Monday down to Sunday; the stronger the colour, the larger the move.</summary>
    public static IHtmlContent Calendar(IReadOnlyList<CalendarDay> days, double fullColourPercent, double nothing, string label)
    {
        ArgumentNullException.ThrowIfNull(days);
        const int Step = 20, Side = 16, DaysOfWeek = 7;
        const double FaintestColour = 0.3;
        var first = days[0].Date.AddDays(-PriceSeries.Place(days[0].Date));
        var weeks = (days[^1].Date.DayNumber - first.DayNumber) / DaysOfWeek + 1;
        var html = new StringBuilder(Text($"<div class=\"calendar\"><svg viewBox=\"0 0 {weeks * Step - (Step - Side)} {DaysOfWeek * Step - (Step - Side)}\" role=\"img\" aria-label=\"")).Append(Encode(label)).Append("\">");
        foreach (var day in days)
        {
            var place = day.Date.DayNumber - first.DayNumber;
            var style = day.Percent is not { } percent ? "unread" : percent >= nothing ? "up" : percent <= -nothing ? "down" : "still";
            var strength = day.Percent is { } move && style is "up" or "down" ? Math.Min(1, FaintestColour + (1 - FaintestColour) * Math.Abs(move) / fullColourPercent) : 1;
            html.Append(Text($"<rect class=\"{style}\" x=\"{place / DaysOfWeek * Step}\" y=\"{place % DaysOfWeek * Step}\" width=\"{Side}\" height=\"{Side}\" rx=\"4\" fill-opacity=\"{strength:0.##}\"><title>"))
                .Append(Encode(day.Reading)).Append("</title></rect>");
        }

        html.Append("</svg><p class=\"plot__dates\" aria-hidden=\"true\">");
        foreach (var month in days.Select(day => new DateOnly(day.Date.Year, day.Date.Month, 1)).Distinct())
        {
            html.Append("<span>").Append(month.ToString("MMM", CultureInfo.InvariantCulture)).Append("</span>");
        }

        return new HtmlString(html.Append("</p></div>").ToString());
    }

    /// <summary>A bar that lies on its side, with a name and a value.</summary>
    /// <param name="Name">The name.</param>
    /// <param name="Size">How long it is, in percent.</param>
    /// <param name="Value">The value beside it.</param>
    /// <param name="ValueNote">The second line of the value, or null.</param>
    /// <param name="Style">The name of its colour.</param>
    public sealed record Row(string Name, double Size, string Value, string? ValueNote, string Style);

    public static IHtmlContent Rows(IReadOnlyList<Row> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var html = new StringBuilder("<ul class=\"rows\">");
        foreach (var row in rows)
        {
            html.Append("<li class=\"").Append(row.Style).Append("\"><span class=\"rows__name\">").Append(Encode(row.Name))
                .Append(Text($"</span><svg aria-hidden=\"true\"><rect width=\"{Math.Max(1, row.Size):0.##}%\" height=\"100%\" rx=\"4\"/></svg><span class=\"rows__value\">")).Append(Encode(row.Value));
            if (row.ValueNote is not null)
            {
                html.Append("<small>").Append(Encode(row.ValueNote)).Append("</small>");
            }

            html.Append("</span></li>");
        }

        return new HtmlString(html.Append("</ul>").ToString());
    }

    /// <summary>The way from the lowest to the highest price with the place of today's.</summary>
    public static IHtmlContent Range(double share, string now, string lowest, string highest)
    {
        const double Ends = 1.5;
        var place = Ends + share * (100 - 2 * Ends);
        var side = place < SideShare ? "start" : place > 100 - SideShare ? "end" : "middle";
        return new HtmlString(new StringBuilder("<div class=\"range\"><svg aria-hidden=\"true\"><defs><linearGradient id=\"range-colours\"><stop class=\"range__low\"/><stop class=\"range__middle\" offset=\".5\"/><stop class=\"range__high\" offset=\"1\"/></linearGradient></defs>")
            .Append(Text($"<rect fill=\"url(#range-colours)\" y=\"44\" width=\"100%\" height=\"14\" rx=\"7\"/><svg x=\"{place:0.##}%\" overflow=\"visible\"><rect class=\"range__now\" x=\"-6\" y=\"35\" width=\"12\" height=\"32\" rx=\"6\"/></svg><text x=\"{place:0.##}%\" y=\"22\" text-anchor=\"{side}\">"))
            .Append(Encode(now)).Append("</text></svg><p><span>").Append(Encode(lowest)).Append("</span><span>").Append(Encode(highest)).Append("</span></p></div>").ToString());
    }

    /// <summary>A price on the scale of a chart: "1.40B" beside "1.45B", with as many decimals as the step between them needs.</summary>
    public string ScaleText(double value, double step)
    {
        if (format.IsCopper)
        {
            value /= CopperPerGold;
            step /= CopperPerGold;
        }

        var (unit, letter) = Math.Abs(value) switch
        {
            >= Trillion => (Trillion, "T"),
            >= Billion => (Billion, "B"),
            >= Million => (Million, "M"),
            >= 10 * Thousand => (Thousand, "K"),
            _ => (1, string.Empty),
        };
        var decimals = Math.Clamp((int)Math.Ceiling(-Math.Log10(step / unit) - 1e-9), 0, 8);
        return format.Prefix + (value / unit).ToString("N" + decimals.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture) + letter + (format.IsCopper ? "g" : string.Empty);
    }

    /// <summary>Round numbers between two values: 1, 2, 2.5 or 5 times a power of ten apart.</summary>
    private static IEnumerable<double> Ticks(double low, double high)
    {
        var step = TickStep(low, high);
        for (var tick = Math.Ceiling(low / step - 1e-9) * step; tick <= high + step * 1e-9; tick += step)
        {
            yield return tick;
        }
    }

    private static double TickStep(double low, double high)
    {
        var rough = (high - low) / 3;
        var power = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        return new[] { 1, 2, 2.5, 5, 10 }.First(times => times * power >= rough * 0.8) * power;
    }

    /// <summary>The lowest and highest value of the scale. A small change must not look like a crash: the scale covers at least a few percent.</summary>
    private static (double Low, double High) Room(double low, double high, bool isPercent)
    {
        var smallest = isPercent ? 4 : Math.Abs(high) * 0.05;
        var missing = Math.Max(0, smallest - (high - low)) / 2;
        low -= missing;
        high += missing;
        var edge = (high - low) * Edge;
        return (low - edge * 1.6, high + edge);
    }

    private StringBuilder Open(string kind, double low, double high, DateOnly firstDay, bool isPercent) =>
        new StringBuilder("<div class=\"plot plot--scaled\" data-plot=\"").Append(kind)
            .Append(Text($"\" data-low=\"{low:R}\" data-high=\"{high:R}\" data-first-day=\"{firstDay:yyyy-MM-dd}\""))
            .Append(isPercent ? " data-percent" : $" data-prefix=\"{Encode(format.Prefix)}\" data-suffix=\"{Encode(format.Suffix)}\" data-decimals=\"{format.Decimals}\"{(format.IsCopper ? " data-copper" : "")}")
            .Append('>');

    private void AppendScale(StringBuilder html, double low, double high, bool isPercent)
    {
        var step = TickStep(low, high);
        foreach (var tick in Ticks(low, high))
        {
            html.Append(Text($"<text class=\"plot__scale\" x=\"100%\" dx=\"10\" y=\"{Down(tick, low, high):0.##}%\" dy=\"4\">"))
                .Append(Encode(isPercent ? (tick > 1e-9 ? "+" : tick < -1e-9 ? "−" : "") + Math.Abs(Math.Round(tick, 2)).ToString("0.##", CultureInfo.InvariantCulture) + "%" : ScaleText(tick, step)))
                .Append("</text>");
        }
    }

    private static string Path(PlotLine line, double low, double high)
    {
        var last = line.Values.Count - 1;
        var solid = new StringBuilder();
        var dotted = new StringBuilder();
        var before = 0;
        for (var index = 0; index <= last; index++)
        {
            if (line.IsRead is not null && !line.IsRead[index] && index < last)
            {
                continue;
            }

            var place = Text($"{Across(index, last) * 10:0.#} {Down(line.Values[index], low, high) * 10:0.#}");
            if (index > 0 && index - before > 1)
            {
                dotted.Append(Text($"M{Across(before, last) * 10:0.#} {Down(line.Values[before], low, high) * 10:0.#}L")).Append(place);
                solid.Append('M').Append(place);
            }
            else
            {
                solid.Append(index == 0 ? 'M' : 'L').Append(place);
            }

            before = index;
        }

        var drawn = $"<path class=\"plot__line plot__line--{line.Style}\" d=\"{solid}\"/>";
        return dotted.Length == 0 ? drawn : drawn + $"<path class=\"plot__line plot__line--{line.Style} plot__line--unread\" d=\"{dotted}\"/>";
    }

    private static string Points(IReadOnlyList<double> values, double low, double high) =>
        string.Join('L', values.Select((value, index) => Text($"{Across(index, values.Count - 1) * 10:0.#} {Down(value, low, high) * 10:0.#}")));

    /// <summary>Up to five dates along the foot; a phone shows the first, the middle and the last.</summary>
    private static List<string> Dates(DateOnly firstDay, int last)
    {
        const int Shown = 5;
        return [.. Enumerable.Range(0, Shown).Select(place => firstDay.AddDays((int)Math.Round((double)last * place / (Shown - 1)))).Select(day => Text($"{day:d MMM}"))];
    }

    private static HtmlString Close(StringBuilder html, IReadOnlyList<string> dates)
    {
        html.Append("</div><p class=\"plot__dates plot__dates--scaled\" aria-hidden=\"true\">");
        foreach (var date in dates)
        {
            html.Append("<span>").Append(date).Append("</span>");
        }

        return new HtmlString(html.Append("</p>").ToString());
    }

    private static string Numbers(IReadOnlyList<double> values) =>
        string.Join(' ', values.Select(value => value.ToString(Math.Abs(value) < 0.01 ? "0.##########" : "0.####", CultureInfo.InvariantCulture)));

    private static double Across(int index, int last) => last == 0 ? 0 : 100.0 * index / last;

    private static double Down(double value, double low, double high) => (high - value) / (high - low) * 100;

    private static string Encode(string text) => HtmlEncoder.Default.Encode(text);

    private static string Text(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
