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

/// <summary>Days a finding speaks of, lit in the plot.</summary>
public sealed record PlotBand(int From, int To);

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

    /// <summary>A line plot: grid, lit days, lines, points with texts. The script reads the numbers from its data attributes.</summary>
    public IHtmlContent Lines(IReadOnlyList<PlotLine> lines, DateOnly firstDay, string label, bool isPercent = false, IReadOnlyList<PlotMark>? marks = null, PlotBand? band = null, double? floor = null, double? ceiling = null, string? area = null)
    {
        ArgumentNullException.ThrowIfNull(lines);
        var all = lines.SelectMany(line => line.Values).ToList();
        var (low, high) = Room(floor ?? all.Min(), ceiling ?? all.Max(), isPercent, isFixedTop: ceiling is not null);
        var last = lines[0].Values.Count - 1;
        var html = Open("lines", low, high, firstDay, isPercent)
            .Append("<svg class=\"plot__lines\" viewBox=\"0 0 1000 1000\" preserveAspectRatio=\"none\" role=\"img\" aria-label=\"").Append(Encode(label)).Append("\">");
        if (band is not null)
        {
            var from = Across(band.From, last) * 10;
            html.Append(Text($"<rect class=\"plot__band\" x=\"{from:0.#}\" y=\"0\" width=\"{Math.Max(3, Across(band.To, last) * 10 - from):0.#}\" height=\"1000\"/>"));
        }

        foreach (var tick in Ticks(low, high))
        {
            html.Append(Text($"<path class=\"plot__grid{(isPercent && Math.Abs(tick) < 1e-9 ? " plot__grid--zero" : "")}\" d=\"M0 {Down(tick, low, high) * 10:0.#}H1000\"/>"));
        }

        if (area is not null)
        {
            var bottom = area == "down" ? Down(Math.Min(high, 0), low, high) * 10 : 1000;
            html.Append(Text($"<path class=\"plot__area plot__area--{area}\" d=\"M0 {bottom:0.#}L{Points(lines[0].Values, low, high)}L1000 {bottom:0.#}Z\"/>"));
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
            if (lines[index].Style != "average")
            {
                html.Append("<data hidden value=\"").Append(Numbers(lines[index].Values)).Append("\"></data>");
            }
        }

        return Close(html, Dates(firstDay, last));
    }

    /// <summary>A candle for every few days: from its first to its last price, with a thin line to the highest and the lowest.</summary>
    public IHtmlContent Candles(PriceSeries series, int daysPerCandle, string label, Func<int, int, string> reading)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(reading);
        var candles = new List<(int From, int To)>();
        for (var to = series.LastIndex; to > 0; to -= daysPerCandle)
        {
            candles.Insert(0, (Math.Max(0, to - daysPerCandle), to));
        }

        var (low, high) = Room(series.Days.Min(day => day.Price), series.Days.Max(day => day.Price), isPercent: false, isFixedTop: false);
        var wide = 100.0 / candles.Count;
        var html = Open("bars", low, high, series.Days[0].Date, isPercent: false).Append("<svg class=\"plot__texts\" role=\"img\" aria-label=\"").Append(Encode(label)).Append("\">");
        foreach (var tick in Ticks(low, high))
        {
            html.Append(Text($"<line class=\"plot__grid\" x1=\"0\" x2=\"100%\" y1=\"{Down(tick, low, high):0.##}%\" y2=\"{Down(tick, low, high):0.##}%\"/>"));
        }

        AppendScale(html, low, high, isPercent: false);
        for (var place = 0; place < candles.Count; place++)
        {
            var (from, to) = candles[place];
            var prices = series.Days.Skip(from).Take(to - from + 1).Select(day => day.Price).ToList();
            double open = Down(prices[0], low, high), close = Down(prices[^1], low, high);
            var middle = (place + 0.5) * wide;
            html.Append(Text($"<g class=\"{(prices[^1] >= prices[0] ? "up" : "down")}\" data-say=\"")).Append(Encode(reading(from, to)))
                .Append(Text($"\"><rect class=\"plot__touch\" x=\"{place * wide:0.###}%\" width=\"{wide:0.###}%\" height=\"100%\"/><line x1=\"{middle:0.###}%\" x2=\"{middle:0.###}%\" y1=\"{Down(prices.Max(), low, high):0.##}%\" y2=\"{Down(prices.Min(), low, high):0.##}%\"/><rect x=\"{middle - wide * 0.34:0.###}%\" y=\"{Math.Min(open, close):0.##}%\" width=\"{wide * 0.68:0.###}%\" height=\"{Math.Max(0.6, Math.Abs(open - close)):0.##}%\"/></g>"));
        }

        return Close(html.Append("</svg>"), Dates(series.Days[0].Date, series.LastIndex));
    }

    /// <summary>Upright bars from a line at zero, or from the foot when none is below it.</summary>
    public static IHtmlContent Bars(IReadOnlyList<PlotBar> bars, string label, IReadOnlyList<string>? foot = null)
    {
        ArgumentNullException.ThrowIfNull(bars);
        const double Room = 12;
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
        html.Append(foot is null ? "<p class=\"plot__names\" aria-hidden=\"true\">" : "<p class=\"plot__dates\" aria-hidden=\"true\">");
        foreach (var name in foot ?? [.. bars.Select(bar => bar.Name)])
        {
            html.Append("<span>").Append(Encode(name)).Append("</span>");
        }

        return new HtmlString(html.Append("</p>").ToString());
    }

    /// <summary>A square for every day: a column is a week, a row a day of the week. The stronger the colour, the larger the change.</summary>
    /// <param name="series">The prices.</param>
    /// <param name="strongest">The change that has the full colour.</param>
    /// <param name="label">What the picture shows, for those who hear the page.</param>
    /// <param name="reading">What a day says when it is touched.</param>
    /// <param name="lit">The days a headline speaks of.</param>
    public static IHtmlContent Calendar(PriceSeries series, double strongest, string label, Func<PriceDay, DayChange?, string> reading, PlotBand? lit = null)
    {
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(reading);
        const int Step = 20;
        const int Square = 17;
        const int Steps = 4;
        var first = series.Days[0].Date;
        var before = PriceSeries.Place(first);
        var weeks = (series.LastIndex + before) / 7 + 1;
        var changes = series.Changes.ToDictionary(change => change.Index);
        var html = new StringBuilder(Text($"<div class=\"calendar calendar--{(weeks > 30 ? "year" : weeks > 12 ? "months" : "weeks")}\" data-plot=\"cells\"><svg viewBox=\"0 -18 {weeks * Step} {7 * Step + 16}\" role=\"img\" aria-label=\"")).Append(Encode(label)).Append("\">");
        var month = 0;
        for (var index = 0; index <= series.LastIndex; index++)
        {
            var day = series.Days[index];
            var column = (index + before) / 7;
            if (day.Date.Month != month && (index + before) % 7 == 0)
            {
                // A month whose name would run out of the picture, or into the next one, has none.
                if (column < weeks - 1 && (month != 0 || day.Date.Day < 15))
                {
                    html.Append(Text($"<text x=\"{column * Step}\" y=\"-6\">{day.Date:MMM}</text>"));
                }

                month = day.Date.Month;
            }

            changes.TryGetValue(index, out var change);
            var strength = change is null ? 0 : Math.Min(Steps, (int)Math.Ceiling(Math.Abs(change.Percent) / strongest * Steps - 0.15));
            var style = index == 0 ? null : change is null ? "is-unread" : strength == 0 ? "is-still" : (change.Percent > 0 ? "up-" : "down-") + strength.ToString(CultureInfo.InvariantCulture);
            if (style is not null)
            {
                html.Append(Text($"<rect class=\"{style}{(lit is not null && index > lit.From && index <= lit.To ? " is-lit" : "")}\" x=\"{column * Step}\" y=\"{(index + before) % 7 * Step}\" width=\"{Square}\" height=\"{Square}\" data-say=\""))
                    .Append(Encode(reading(day, change))).Append("\"/>");
            }
        }

        return new HtmlString(html.Append("</svg></div>").ToString());
    }

    /// <summary>Bars that lie on their side, each with a name, a second line and a value.</summary>
    /// <param name="Name">The name.</param>
    /// <param name="Note">The second line, or null.</param>
    /// <param name="From">Where the bar begins, in percent.</param>
    /// <param name="Size">How long it is, in percent.</param>
    /// <param name="Value">The value beside it.</param>
    /// <param name="ValueNote">The second line of the value, or null.</param>
    /// <param name="Style">The name of its colour.</param>
    /// <param name="Url">Where its name leads, or null.</param>
    public sealed record Row(string Name, string? Note, double From, double Size, string Value, string? ValueNote, string Style, string? Url = null);

    public static IHtmlContent Rows(IReadOnlyList<Row> rows, string style)
    {
        ArgumentNullException.ThrowIfNull(rows);
        var html = new StringBuilder("<ul class=\"rows rows--").Append(style).Append("\">");
        foreach (var row in rows)
        {
            html.Append("<li class=\"").Append(row.Style).Append("\"><span class=\"rows__name\">");
            if (row.Url is not null)
            {
                html.Append("<a href=\"").Append(Encode(row.Url)).Append("\">").Append(Encode(row.Name)).Append("</a>");
            }
            else
            {
                html.Append(Encode(row.Name));
            }

            if (row.Note is not null)
            {
                html.Append("<small>").Append(Encode(row.Note)).Append("</small>");
            }

            html.Append(Text($"</span><svg aria-hidden=\"true\"><rect class=\"rows__track\" y=\"50%\" width=\"100%\" height=\"1\"/><rect class=\"rows__bar\" x=\"{row.From:0.##}%\" y=\"15%\" width=\"{Math.Max(0.4, row.Size):0.##}%\" height=\"70%\"/></svg><span class=\"rows__value\">")).Append(Encode(row.Value));
            if (row.ValueNote is not null)
            {
                html.Append("<small>").Append(Encode(row.ValueNote)).Append("</small>");
            }

            html.Append("</span></li>");
        }

        return new HtmlString(html.Append("</ul>").ToString());
    }

    /// <summary>The range between two prices with the place of today's.</summary>
    public static IHtmlContent Range(double share) =>
        new HtmlString(Text($"<svg class=\"analytics__range\" aria-hidden=\"true\"><rect y=\"9\" width=\"100%\" height=\"8\" rx=\"4\"/><circle cx=\"{2 + share * 96:0.##}%\" cy=\"13\" r=\"9\"/></svg>"));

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
        var rough = (high - low) / 4;
        var power = Math.Pow(10, Math.Floor(Math.Log10(rough)));
        return new[] { 1, 2, 2.5, 5, 10 }.First(times => times * power >= rough * 0.8) * power;
    }

    /// <summary>The lowest and highest value of the scale. A small change must not look like a crash: the scale covers at least a few percent.</summary>
    private static (double Low, double High) Room(double low, double high, bool isPercent, bool isFixedTop)
    {
        var smallest = isPercent ? 4 : Math.Abs(high) * 0.05;
        var missing = Math.Max(0, smallest - (high - low)) / 2;
        low -= missing;
        high += isFixedTop ? 0 : missing;
        var edge = (high - low) * Edge;
        return (low - edge, isFixedTop ? high : high + edge);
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
