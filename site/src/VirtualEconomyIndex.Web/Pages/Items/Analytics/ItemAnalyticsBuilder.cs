using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.Worth;

namespace VirtualEconomyIndex.Web.Pages.Items.Analytics;

/// <summary>One chart of the page: what it found, as one large number and a few words, and the drawing that shows it.</summary>
/// <param name="Key">Its place on the page, for links.</param>
/// <param name="Finding">The large number or word: "−45 platinum".</param>
/// <param name="Words">What it says: "if you bought a year ago". Both make sense without the rest of the page, because people pass on pictures of it.</param>
/// <param name="Direction">The colour of the number: "gain", "loss" or null.</param>
/// <param name="Chart">The drawing, or null when it is made of pictures.</param>
public sealed record AnalyticsPanel(string Key, string Finding, string Words, string? Direction, IHtmlContent? Chart)
{
    /// <summary>The days a visitor can choose, as plain links.</summary>
    public IReadOnlyList<ChoiceItem> Choices { get; init; } = [];

    /// <summary>The pieces the price buys, drawn one by one.</summary>
    public AnalyticsPieces? Pieces { get; init; }

    /// <summary>What it is compared with.</summary>
    public IReadOnlyList<AnalyticsPartner> Partners { get; init; } = [];

    /// <summary>The names of the lines, with the style of each.</summary>
    public IReadOnlyList<(string Style, string Text)> Legend { get; init; } = [];

    public string Sentence => Finding + " " + Words;
}

/// <summary>So many of one item cost as much as one of the other.</summary>
public sealed record AnalyticsPieces(int Count, string? ImageKey, string Url);

/// <summary>An item or a gear set the price can be compared with.</summary>
public sealed record AnalyticsPartner(string Value, string Name, string Url, string? ImageKey, bool IsCurrent);

/// <summary>What the page prints.</summary>
public sealed record ItemAnalytics(
    ItemPageContext Context,
    string Name,
    string? Version,
    string PriceText,
    string ItemPath,
    IReadOnlyList<AnalyticsPanel> Panels,
    string Note,
    string Address);

/// <summary>The other line of the comparison.</summary>
public sealed record PartnerLine(string Name, IReadOnlyList<PriceDay> Days);

/// <summary>
/// Reads the prices of one item and says what each chart found: one large number and a few words. A chart its prices can't carry is left
/// out. Nothing is guessed: everything is counted from the closes, offers and versions on the page.
/// </summary>
public sealed class ItemAnalyticsBuilder(IDisplayFormatter formatter, IStringLocalizer<ItemAnalyticsModel> text, KnownItems knownItems, IOptions<GameHubOptions> hub, IOptions<ItemAnalyticsOptions> options)
{
    private const int Week = 7;
    private const int Month = 30;
    private const int Quarter = 90;

    /// <summary>A year of prices may begin some days late.</summary>
    private const int YearFrom = 350;

    private const int FewestDaysOfFirstMonth = 20;

    /// <summary>A price that moved less than this, in percent, stood still.</summary>
    private const double Nothing = 0.05;

    private ItemAnalyticsOptions Options => options.Value;

    /// <param name="context">The item and its version.</param>
    /// <param name="series">Its daily prices.</param>
    /// <param name="days">The days the visitor chose for the first chart; null for all.</param>
    /// <param name="partners">What it can be compared with.</param>
    /// <param name="partner">What it is compared with.</param>
    public ItemAnalytics Build(ItemPageContext context, PriceSeries series, int? days, IReadOnlyList<AnalyticsPartner> partners, PartnerLine? partner)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(series);
        var item = context.Item;
        var drawing = new AnalyticsDrawing(formatter.PageNumberFormat);
        var name = GameHubItemReader.ShortName(item.Item.Name);
        List<AnalyticsPanel?> panels =
        [
            series.LastIndex < PeriodChange.MinimumDays ? null : Price(series, days, drawing, ItemPageBodyBuilder.AnalyticsPath(context), name),
            Bought(series),
            Months(series),
            Calendar(series),
            Weekdays(series),
            Calm(series),
            Compared(series, partners, partner, drawing, name),
            Markets(context),
            Versions(context),
            Pieces(context, series.Last),
            LowestAndHighest(series),
        ];
        return new ItemAnalytics(
            context,
            name,
            item.Variants.Count > 1 ? VariantLabels.Shown(context.SelectedVariant?.Label) : null,
            Money(series.Last),
            ItemPageBodyBuilder.SamePagePath(context, Components.PriceChart.ChartRangeLinks.Default, compare: null),
            [.. panels.OfType<AnalyticsPanel>()],
            series.LastIndex < PeriodChange.MinimumDays ? text["NoteYoung"].Value : Note(series),
            Options.Address);
    }

    private AnalyticsPanel Price(PriceSeries whole, int? days, AnalyticsDrawing drawing, string path, string name)
    {
        var series = whole.Newest(days ?? whole.LastIndex);
        List<ChoiceItem> choices = [];
        List<int> spans = [Month, Quarter];
        spans.RemoveAll(span => span >= whole.LastIndex - 3);
        if (spans.Count > 0)
        {
            choices =
            [
                .. spans.Select(span => new ChoiceItem(text["Days", span].Value, Address(path, span), days == span, "nofollow")),
                new ChoiceItem(whole.LastIndex >= YearFrom ? text["Year"].Value : text["Days", whole.LastIndex].Value, Address(path, null), spans.TrueForAll(span => span != days), "nofollow"),
            ];
        }

        var change = series.ChangeSince(0);
        var high = series.Days[series.HighestIndex];
        var low = series.Days[series.LowestIndex];
        List<PlotMark> marks = high.Price > low.Price
            ? [new(series.HighestIndex, high.Price, Money(high.Price), true), new(series.LowestIndex, low.Price, Money(low.Price), false)]
            : [];
        return new AnalyticsPanel(
            "price",
            Signed(change),
            text["In", Span(series)].Value,
            Direction(change),
            drawing.Lines([new(Direction(change) ?? "still", [.. series.Days.Select(day => day.Price)], [.. series.Days.Select(day => day.IsRead)])], series.Days[0].Date, text["PriceOf", name].Value, marks: marks))
        {
            Choices = choices,
        };
    }

    /// <summary>The price in every shop, city or trade hub.</summary>
    private AnalyticsPanel? Markets(ItemPageContext context)
    {
        var rows = (context.Comparison?.Rows ?? [])
            .Where(row => row.ListedAsk.Amount > 0m)
            .OrderBy(row => row.ListedAsk.Amount)
            .Take(Options.MostMarkets)
            .Select(row => (row.MarketplaceName, Price: (double)row.ListedAsk.Amount))
            .ToList();
        if (rows.Count < 2 || rows[^1].Price <= rows[0].Price)
        {
            return null;
        }

        var saved = (1 - rows[0].Price / rows[^1].Price) * 100;
        var isInGame = !formatter.PricesAreConvertible;
        return new AnalyticsPanel(
            "markets",
            text["Cheaper", Size(saved)].Value,
            text[isInGame ? "CheaperIn" : "CheaperAt", rows[0].MarketplaceName, rows[^1].MarketplaceName].Value,
            "gain",
            AnalyticsDrawing.Rows([.. rows.Select((row, place) => new AnalyticsDrawing.Row(row.MarketplaceName, row.Price / rows[^1].Price * 100, Money(row.Price), place == 0 ? text["Cheapest"].Value : "+" + Size((row.Price / rows[0].Price - 1) * 100), place == 0 ? "is-lit" : "is-plain"))]));
    }

    /// <summary>The price of every wear, quality, rank or finish.</summary>
    private AnalyticsPanel? Versions(ItemPageContext context)
    {
        var rows = context.Item.Variants
            .Where(variant => variant.ReferencePrice?.Amount > 0m)
            .Select(variant => (Variant: variant, Price: (double)variant.ReferencePrice!.Amount))
            .ToList();
        if (rows.Count < 2)
        {
            return null;
        }

        // The versions keep their own order, from new to worn; only too many of them are sorted by price.
        if (rows.Count > Options.MostVersions)
        {
            rows = [.. rows.OrderByDescending(row => row.Price).Take(Options.MostVersions)];
        }

        var dearest = rows.MaxBy(row => row.Price);
        var cheapest = rows.MinBy(row => row.Price);
        var times = dearest.Price / cheapest.Price;
        if (times < 1.02)
        {
            return null;
        }

        return new AnalyticsPanel(
            "versions",
            times >= 2 ? text["Times", times.ToString(times >= 10 ? "N0" : "0.#", CultureInfo.InvariantCulture)].Value : "+" + Size((times - 1) * 100),
            text[times >= 2 ? "VersionTimes" : "VersionMore", dearest.Variant.Label, cheapest.Variant.Label].Value,
            null,
            AnalyticsDrawing.Rows([.. rows.Select(row => new AnalyticsDrawing.Row(row.Variant.Label, row.Price / dearest.Price * 100, Money(row.Price), null, row.Variant.Identifier == context.SelectedVariant?.Identifier ? "is-lit" : "is-plain"))]));
    }

    /// <summary>How many of a well known item one of these costs, or how many of these buy one of that.</summary>
    private AnalyticsPanel? Pieces(ItemPageContext context, double price)
    {
        var item = context.Item;
        var name = KnownItemName.Of(item.Item.Name);
        var own = ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug);
        var money = Options.MoneyItems.GetValueOrDefault(item.Game.Slug);
        var famous = (hub.Value.KnownItemSlugs.GetValueOrDefault(item.Game.Slug) ?? []).Select(slug => ItemPageBodyBuilder.ItemPath(item.Game.Slug, slug)).ToHashSet(StringComparer.Ordinal);
        var best = knownItems.For(item.Game.Slug, formatter.PricesAreConvertible)
            .Where(known => known.Path != own && known.Price > 0m && known.GameSlug == item.Game.Slug && ItemDrawing.RealPicture(known.ImageKey) is not null)
            .Select((known, rank) => (Known: known, Rank: rank, Ratio: Math.Max(price / (double)known.Price, (double)known.Price / price), IsDearer: price >= (double)known.Price))
            .Where(match => match.Ratio >= Options.FewestPieces && match.Ratio <= Options.MostPieces
                && Math.Abs(Math.Round(match.Ratio) / match.Ratio - 1) * 100 <= Options.PieceDifferencePercent)
            .OrderByDescending(match => match.Known.Path == money)
            .ThenByDescending(match => famous.Contains(match.Known.Path))
            .ThenByDescending(match => match.IsDearer)
            .ThenBy(match => Math.Abs(match.Ratio - 24) > 20)
            .ThenBy(match => match.Rank)
            .FirstOrDefault();
        var ownPicture = ItemDrawing.RealPicture(item.Item.ImageSourceUrl);
        if (best.Known is null || (!best.IsDearer && ownPicture is null))
        {
            return null;
        }

        var count = (int)Math.Round(best.Ratio);
        var known = ItemDrawing.RealPicture(best.Known.ImageKey);
        return new AnalyticsPanel(
            "pieces",
            text["PieceCount", count].Value,
            text["Pieces", best.IsDearer ? best.Known.Name : name, best.IsDearer ? name : best.Known.Name].Value,
            null,
            null)
        {
            Pieces = new AnalyticsPieces(count, best.IsDearer ? known : ownPicture, best.Known.Path),
        };
    }

    /// <summary>What it cost on some days in the past, and what became of that money.</summary>
    private AnalyticsPanel? Bought(PriceSeries series)
    {
        var rows = new[] { (Days: Week, Key: "WeekAgo"), (Days: Month, Key: "MonthAgo"), (Days: Quarter, Key: "QuarterAgo"), (Days: 180, Key: "HalfYearAgo"), (Days: 364, Key: "YearAgo") }
            .Where(when => when.Days <= series.LastIndex + 1)
            .Select(when => (when.Key, Then: series.Days[Math.Max(0, series.LastIndex - when.Days)].Price))
            .Select(row => (row.Key, row.Then, Percent: (series.Last / row.Then - 1) * 100))
            .ToList();
        if (rows.Count < 2)
        {
            return null;
        }

        var most = rows.MaxBy(row => Math.Abs(row.Percent));
        if (Math.Abs(most.Percent) < Nothing)
        {
            return null;
        }

        return new AnalyticsPanel(
            "bought",
            Difference(most.Then),
            text["Bought", text[most.Key].Value].Value,
            Direction(most.Percent),
            AnalyticsDrawing.Rows([.. rows.Select(row => new AnalyticsDrawing.Row(
                text[row.Key].Value,
                Math.Abs(row.Percent) / Math.Abs(most.Percent) * 100,
                Signed(row.Percent),
                Difference(row.Then),
                row.Percent >= 0 ? "up" : "down"))]));

        string Difference(double then) => (series.Last < then ? "−" : "+") + Money(Math.Abs(series.Last - then));
    }

    private AnalyticsPanel? Months(PriceSeries series)
    {
        var months = series.Months(FewestDaysOfFirstMonth);
        if (months.Count < 3 || months.All(month => Math.Abs(month.Percent) < 0.1))
        {
            return null;
        }

        var best = months.MaxBy(month => month.Percent)!;
        var worst = months.MinBy(month => month.Percent)!;
        var isFall = Math.Abs(worst.Percent) > best.Percent;
        var told = isFall ? worst : best;
        var hasTexts = months.Max(month => Math.Abs(month.Percent)) < 1000;
        return new AnalyticsPanel(
            "months",
            Signed(told.Percent),
            text[isFall ? "WorstMonth" : "BestMonth", told.Month.ToString("MMMM", CultureInfo.InvariantCulture)].Value,
            Direction(told.Percent),
            AnalyticsDrawing.Bars([.. months.Select(month => new PlotBar(
                month.Month.ToString("MMM", CultureInfo.InvariantCulture),
                month.Percent,
                hasTexts ? BarText(month.Percent) : null,
                text["MonthReading", month.Month.ToString("MMMM", CultureInfo.InvariantCulture), Money(month.From), Money(month.To), Signed(month.Percent)].Value,
                month == told))], text["Months"].Value));
    }

    private AnalyticsPanel? Compared(PriceSeries series, IReadOnlyList<AnalyticsPartner> partners, PartnerLine? partner, AnalyticsDrawing drawing, string name)
    {
        if (partner is null)
        {
            return null;
        }

        var others = partner.Days.ToDictionary(day => day.Date, day => day.Price);
        var shared = series.Days.Where(day => others.ContainsKey(day.Date)).ToList();
        if (shared.Count < Week)
        {
            return null;
        }

        List<double> own = [.. shared.Select(day => (day.Price / shared[0].Price - 1) * 100)];
        List<double> other = [.. shared.Select(day => (others[day.Date] / others[shared[0].Date] - 1) * 100)];
        double mine = own[^1], theirs = other[^1];
        var ahead = mine - theirs;
        var isEven = Math.Abs(ahead) < 1.5;
        var words = text[isEven ? "EvenWith" : ahead > 0 ? "AheadOf" : "BehindIt", partner.Name, Span(shared.Count - 1)].Value;
        var direction = isEven ? null : Direction(ahead);
        return new AnalyticsPanel(
            "comparison",
            text[isEven ? "Even" : ahead > 0 ? "Ahead" : "Behind"].Value,
            words,
            direction,
            drawing.Lines([new(direction ?? "still", own), new("other", other)], shared[0].Date, words, isPercent: true))
        {
            Partners = partners,
            Legend = [(direction ?? "still", $"{name} {Signed(mine)}"), ("other", $"{partner.Name} {Signed(theirs)}")],
        };
    }

    private AnalyticsPanel? Weekdays(PriceSeries series)
    {
        if (series.LastIndex < Options.FewestDaysForWeekdays || series.StillShare > Options.StillShareLimit)
        {
            return null;
        }

        var usual = series.Weekdays(out var agreement);
        var apart = usual.Max() - usual.Min();
        // A pattern that most weeks do not follow is chance.
        if (apart < Options.WeekdayFewestPercent || agreement < Options.WeekdayAgreement)
        {
            return null;
        }

        int cheapest = usual.ToList().IndexOf(usual.Min()), dearest = usual.ToList().IndexOf(usual.Max());
        return new AnalyticsPanel(
            "weekdays",
            DayName(cheapest),
            text["Weekdays"].Value,
            null,
            AnalyticsDrawing.Bars([.. usual.Select((value, day) => new PlotBar(
                DayName(day)[..3],
                value,
                (value > 0 ? "+" : value < 0 ? "−" : string.Empty) + Math.Abs(value).ToString(apart < 1 ? "0.00" : "0.0", CultureInfo.InvariantCulture) + "%",
                text[value >= 0 ? "WeekdayOver" : "WeekdayUnder", DayName(day), Math.Abs(value).ToString("0.00", CultureInfo.InvariantCulture)].Value,
                day == cheapest))], text["WeekdaysLabel"].Value));
    }

    /// <summary>Every day of the last half year as a square: green when the price rose, red when it fell, empty when it was not read.</summary>
    private AnalyticsPanel? Calendar(PriceSeries series)
    {
        var firstIndex = Math.Max(1, series.Days.Count - Options.CalendarWeeks * Week);
        var changes = series.Changes.Where(change => change.Index >= firstIndex && change.Days == 1).ToDictionary(change => change.Index);
        int up = changes.Values.Count(change => change.Percent >= Nothing), down = changes.Values.Count(change => change.Percent <= -Nothing);
        if (changes.Count < Options.FewestDaysForCalendar || up + down == 0)
        {
            return null;
        }

        var days = Enumerable.Range(firstIndex, series.Days.Count - firstIndex).Select(index => changes.TryGetValue(index, out var change)
            ? new AnalyticsDrawing.CalendarDay(series.Days[index].Date, change.Percent, text["CalendarDay", Day(series.Days[index].Date), Signed(change.Percent)].Value)
            : new AnalyticsDrawing.CalendarDay(series.Days[index].Date, null, text["CalendarUnread", Day(series.Days[index].Date)].Value));
        return new AnalyticsPanel(
            "calendar",
            text[up >= down ? "CalendarUp" : "CalendarDown", Math.Max(up, down)].Value,
            text[up >= down ? "CalendarUpWords" : "CalendarDownWords", Math.Min(up, down), Span(series.Days.Count - firstIndex)].Value,
            up == down ? null : up > down ? "gain" : "loss",
            AnalyticsDrawing.Calendar([.. days], Options.CalendarFullColourPercent, Nothing, text["CalendarLabel"].Value));
    }

    /// <summary>How large the moves of a day usually are: most days are calm, a few are not.</summary>
    private AnalyticsPanel? Calm(PriceSeries series)
    {
        var moves = series.Changes.Where(change => change.Days == 1).Select(change => change.Percent).ToList();
        if (moves.Count < Options.FewestDaysForCalendar || Options.MoveSteps.Count == 0)
        {
            return null;
        }

        var calm = moves.Count(move => Math.Abs(move) < Options.CalmPercent);
        var share = (double)calm / moves.Count;
        if (share < Options.CalmShareWorthTelling || calm == moves.Count)
        {
            return null;
        }

        double[] edges = [Options.CalmPercent, .. Options.MoveSteps.Order()];
        var bars = new List<PlotBar>();
        for (var place = edges.Length - 1; place >= 0; place--)
        {
            bars.Add(Bar(-1, place));
        }

        bars.Add(new PlotBar("±" + Number(edges[0]) + "%", calm, calm.ToString("N0", CultureInfo.InvariantCulture), text["CalmReading", calm, Number(edges[0])].Value, true, "still"));
        for (var place = 0; place < edges.Length; place++)
        {
            bars.Add(Bar(1, place));
        }

        return new AnalyticsPanel(
            "calm",
            Size(share * 100),
            text["Calm", Number(edges[0]), Span(series)].Value,
            null,
            AnalyticsDrawing.Bars(bars, text["CalmLabel"].Value));

        PlotBar Bar(int sign, int place)
        {
            double from = edges[place], to = place + 1 < edges.Length ? edges[place + 1] : double.PositiveInfinity;
            var count = moves.Count(move => Math.Sign(move) == sign && Math.Abs(move) >= from && Math.Abs(move) < to);
            var name = double.IsPositiveInfinity(to) ? text[sign > 0 ? "MoveOver" : "MoveUnder", Number(from)].Value : (sign > 0 ? "+" : "−") + Number(from) + "–" + Number(to) + "%";
            return new PlotBar(name, count, count.ToString("N0", CultureInfo.InvariantCulture), text[sign > 0 ? "MoveUpReading" : "MoveDownReading", count, name].Value, false, sign > 0 ? "up" : "down");
        }

        static string Number(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }

    /// <summary>Where the price stands between its lowest and its highest day.</summary>
    private AnalyticsPanel? LowestAndHighest(PriceSeries series)
    {
        double low = series.Days[series.LowestIndex].Price, high = series.Days[series.HighestIndex].Price;
        if (series.LastIndex < Month || high < low * 1.02)
        {
            return null;
        }

        var share = (series.Last - low) / (high - low);
        var percent = share < 0.5 ? (series.Last / low - 1) * 100 : (series.Last / high - 1) * 100;
        var isAtEnd = Math.Abs(percent) < Nothing;
        return new AnalyticsPanel(
            "range",
            isAtEnd ? text[share < 0.5 ? "Lowest" : "Highest"].Value : Size(Math.Abs(percent)),
            text[isAtEnd ? "PriceIn" : share < 0.5 ? "AboveLowest" : "BelowHighest", Span(series)].Value,
            share < 0.5 == isAtEnd ? "loss" : "gain",
            AnalyticsDrawing.Range(share, Money(series.Last), Money(low), Money(high)));
    }

    private string Note(PriceSeries series)
    {
        var unread = series.Days.Where(day => !day.IsRead).ToList();
        return text["Note", Day(series.Days[0].Date)].Value + (unread.Count == 0 ? string.Empty
            : " " + (unread.Count <= 3 ? text["NoteUnread", string.Join(", ", unread.Select(day => Day(day.Date)))].Value : text["NoteUnreadMany", unread.Count].Value));
    }

    private static string Address(string path, int? days) =>
        path + (days is null ? string.Empty
            : (path.Contains('?', StringComparison.Ordinal) ? "&" : "?") + Components.PriceChart.ChartRangeLinks.RangeParameter + "=" + days.Value.ToString(CultureInfo.InvariantCulture) + "-days") + "#price";

    private static string? Direction(double percent) => percent >= Nothing ? "gain" : percent <= -Nothing ? "loss" : null;

    /// <summary>The price in full, and from a million on in three digits: "1.39B gp".</summary>
    private string Money(double price)
    {
        var format = formatter.PageNumberFormat;
        return format.IsCopper || price < 1e6 ? formatter.FormatCompactPrice((decimal)price) : new AnalyticsDrawing(format).ScaleText(price, price / 100) + format.Suffix;
    }

    private static string Signed(double percent) => (percent > 0 ? "+" : percent < 0 ? "−" : string.Empty) + Size(Math.Abs(percent));

    /// <summary>"8.6%" and "38%": a decimal on 38 says nothing more.</summary>
    private static string Size(double percent) => percent.ToString(percent >= 9.95 ? "N0" : "0.0", CultureInfo.InvariantCulture) + "%";

    private static string BarText(double percent) =>
        Math.Abs(percent) < 0.05 ? "0" : (percent > 0 ? "+" : "−") + Math.Abs(percent).ToString(Math.Abs(percent) >= 9.95 ? "0" : "0.0", CultureInfo.InvariantCulture);

    private string Span(PriceSeries series) => Span(series.LastIndex);

    private string Span(int days) => days >= YearFrom ? text["AYear"].Value : text["Days", days].Value;

    private static string Day(DateOnly date) => date.ToString("d MMM", CultureInfo.InvariantCulture);

    private static string DayName(int place) => CultureInfo.InvariantCulture.DateTimeFormat.GetDayName((DayOfWeek)((place + 1) % Week));
}
