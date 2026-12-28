using System.Globalization;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.Worth;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Analytics;

/// <summary>One chart of the page: what it found, in one sentence, and the drawing that shows it.</summary>
/// <param name="Key">Its place on the page, for links.</param>
/// <param name="Heading">What it found. It makes sense without the rest of the page, because people pass on pictures of it.</param>
/// <param name="Caption">What is drawn.</param>
/// <param name="Score">How striking the finding is; the most striking one leads the page.</param>
/// <param name="Chart">The drawing, or null when it is made of pictures.</param>
/// <param name="IsWide">True for a drawing that needs the whole width.</param>
public sealed record AnalyticsPanel(string Key, string Heading, string Caption, double Score, IHtmlContent? Chart, bool IsWide = false)
{
    /// <summary>Lists of plain links that change this chart.</summary>
    public IReadOnlyList<IReadOnlyList<ChoiceItem>> Choices { get; init; } = [];

    /// <summary>The pieces the price buys, drawn one by one.</summary>
    public AnalyticsPieces? Pieces { get; init; }

    /// <summary>What it is compared with.</summary>
    public IReadOnlyList<AnalyticsPartner> Partners { get; init; } = [];

    public IReadOnlyList<(string Style, string Text)> Legend { get; init; } = [];
}

/// <summary>So many of one item cost as much as one of the other.</summary>
public sealed record AnalyticsPieces(int Count, string? ImageKey, string? OneImageKey, string Url);

/// <summary>An item or a gear set the price can be compared with.</summary>
public sealed record AnalyticsPartner(string Value, string Name, string Url, string? ImageKey, bool IsCurrent);

/// <summary>An item for about the same price.</summary>
public sealed record AnalyticsNeighbour(string Name, string Url, string? ImageKey, string PriceText);

/// <summary>What the page prints.</summary>
public sealed record ItemAnalytics(
    ItemPageContext Context,
    string Name,
    string? Version,
    string PriceText,
    string ItemPath,
    IReadOnlyList<AnalyticsPanel> Panels,
    IReadOnlyList<AnalyticsNeighbour> Neighbours,
    IHtmlContent? Range,
    string LowestText,
    string LowestDay,
    string HighestText,
    string HighestDay,
    string RangeText,
    string Note,
    string Address);

/// <summary>What the visitor chose to see: the days of the price chart, lines or candles.</summary>
public sealed record AnalyticsChoice(int? Days, bool IsCandles);

/// <summary>The other line of the comparison.</summary>
public sealed record PartnerLine(string Name, IReadOnlyList<PriceDay> Days);

/// <summary>
/// Thinks about the prices of one item: finds what is striking in each chart, says it in one sentence, and puts the most striking first. A
/// chart its prices can't carry is left out. Nothing is guessed: every sentence is counted from the closes, offers and versions on the page.
/// </summary>
public sealed class ItemAnalyticsBuilder(IDisplayFormatter formatter, IStringLocalizer<ItemAnalyticsModel> text, KnownItems knownItems, IOptions<GameHubOptions> hub, IOptions<ItemAnalyticsOptions> options)
{
    private const int Week = 7;
    private const int Month = 30;
    private const int Quarter = 90;

    /// <summary>A year of prices may begin some days late.</summary>
    private const int YearFrom = 350;

    private const int FewestDaysOfFirstMonth = 20;
    private const int PriceSteps = 14;

    private ItemAnalyticsOptions Options => options.Value;

    public ItemAnalytics Build(ItemPageContext context, PriceSeries series, AnalyticsChoice choice, IReadOnlyList<AnalyticsPartner> partners, PartnerLine? partner)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(series);
        ArgumentNullException.ThrowIfNull(choice);
        var item = context.Item;
        var drawing = new AnalyticsDrawing(formatter.PageNumberFormat);
        var path = ItemPageBodyBuilder.AnalyticsPath(context);
        var name = GameHubItemReader.ShortName(item.Item.Name);
        List<AnalyticsPanel?> found =
        [
            series.LastIndex < PeriodChange.MinimumDays ? null : Price(series, choice, drawing, path, name),
            Markets(context),
            Versions(context),
            Pieces(context, series.Last),
            Bought(series),
            Months(series),
            EveryDay(series),
            Compared(series, partners, partner, drawing, name),
            Weekdays(series),
            WhereItWas(series, drawing),
            WeekSizes(series),
            FromTheTop(series, drawing),
        ];

        // The most striking one first; the plain price chart is never far from the top.
        var panels = found.OfType<AnalyticsPanel>().OrderByDescending(panel => panel.Score).ToList();
        var place = panels.FindIndex(panel => panel.Key == "price");
        if (place > 1)
        {
            var price = panels[place];
            panels.RemoveAt(place);
            panels.Insert(1, price);
        }

        var low = series.Days[series.LowestIndex];
        var high = series.Days[series.HighestIndex];
        var share = high.Price <= low.Price ? 0.5 : (series.Last - low.Price) / (high.Price - low.Price);
        var hasVersions = item.Variants.Count > 1;
        return new ItemAnalytics(
            context,
            name,
            hasVersions ? VariantLabels.Shown(context.SelectedVariant?.Label) : null,
            Money(series.Last),
            ItemPageBodyBuilder.SamePagePath(context, Components.PriceChart.ChartRangeLinks.Default, compare: null),
            panels,
            Neighbours(item),
            series.LastIndex < PeriodChange.MinimumDays ? null : AnalyticsDrawing.Range(share),
            Money(low.Price),
            Day(low.Date),
            Money(high.Price),
            Day(high.Date),
            text["RangeOf", Span(series)].Value,
            series.LastIndex < PeriodChange.MinimumDays ? text["NoteYoung"].Value : Note(series),
            Options.Address);
    }

    private AnalyticsPanel Price(PriceSeries whole, AnalyticsChoice choice, AnalyticsDrawing drawing, string path, string name)
    {
        var days = choice.Days ?? whole.LastIndex;
        var series = whole.Newest(days);
        var finding = series.Strongest(Options);
        var choices = new List<IReadOnlyList<ChoiceItem>>();
        var kind = choice.IsCandles ? "candles" : null;
        List<int> spans = [Month, Quarter];
        spans.RemoveAll(span => span >= whole.LastIndex - 3);
        if (whole.LastIndex > Week * 2)
        {
            choices.Add([
                new ChoiceItem(text["Line"].Value, Address(path, "price", choice.Days, null), !choice.IsCandles, "nofollow"),
                new ChoiceItem(text["Candles"].Value, Address(path, "price", choice.Days, "candles"), choice.IsCandles, "nofollow"),
            ]);
        }

        if (spans.Count > 0)
        {
            choices.Add([
                .. spans.Select(span => new ChoiceItem(text["Days", span].Value, Address(path, "price", span, kind), choice.Days == span, "nofollow")),
                new ChoiceItem(whole.LastIndex >= YearFrom ? text["Year"].Value : text["Days", whole.LastIndex].Value, Address(path, "price", null, kind), choice.Days is null || spans.TrueForAll(span => span != choice.Days), "nofollow"),
            ]);
        }

        var change = formatter.FormatChangePercent((decimal)series.ChangeSince(0));
        var label = text["PriceOf", name].Value;
        if (choice.IsCandles)
        {
            var candleDays = series.LastIndex > 200 ? Week : series.LastIndex > 60 ? 3 : 1;
            return new AnalyticsPanel("price", Sentence(finding, series), text["CandleCaption", candleDays, change, Span(series)].Value, finding.Score,
                drawing.Candles(series, candleDays, label, (from, to) => text["CandleReading", Day(series.Days[from].Date), Day(series.Days[to].Date), Money(series.Days[from].Price), Money(series.Days[to].Price), Signed((series.Days[to].Price / series.Days[from].Price - 1) * 100)].Value),
                IsWide: true)
            { Choices = choices };
        }

        List<PlotLine> lines = [new("own", [.. series.Days.Select(day => day.Price)], [.. series.Days.Select(day => day.IsRead)])];
        var hasAverage = series.LastIndex > 60;
        if (hasAverage)
        {
            var skipped = whole.Days.Count - series.Days.Count;
            lines.Add(new("average", [.. series.Days.Select((_, index) => whole.Days.Skip(Math.Max(0, skipped + index - Month + 1)).Take(Math.Min(Month, skipped + index + 1)).Average(day => day.Price))]));
        }

        var high = series.Days[series.HighestIndex];
        var low = series.Days[series.LowestIndex];
        List<PlotMark> marks = high.Price > low.Price
            ? [new(series.HighestIndex, high.Price, Money(high.Price), true), new(series.LowestIndex, low.Price, Money(low.Price), false)]
            : [];
        var isSpan = finding.TextKey is "FellInADay" or "JumpedInADay" or "FellAndCameBack" or "RoseAndLostIt" or "WeeksUp" or "WeeksDown";
        return new AnalyticsPanel("price", Sentence(finding, series), text["PriceCaption", Money(series.Last), change, Span(series)].Value, finding.Score,
            drawing.Lines(lines, series.Days[0].Date, label, marks: marks, band: isSpan ? new PlotBand(finding.From, finding.To) : null, area: "own"),
            IsWide: true)
        {
            Choices = choices,
            Legend = hasAverage ? [("average", text["Average"].Value)] : [],
        };
    }

    private string Sentence(PriceFinding finding, PriceSeries series)
    {
        var from = series.Days[finding.From].Date;
        var to = series.Days[finding.To].Date;
        switch (finding.TextKey)
        {
            case "LowestNow" or "HighestNow":
                return text[finding.TextKey, Span(series)].Value;
            case "DownSince":
                var part = finding.Amount switch
                {
                    > 0.47 and < 0.53 => "Half",
                    > 0.315 and < 0.35 => "Third",
                    > 0.235 and < 0.265 => "Quarter",
                    > 0.19 and < 0.21 => "Fifth",
                    > 0.094 and < 0.106 => "Tenth",
                    _ => null,
                };
                return part is null
                    ? text["DownSince", Size((1 - finding.Amount) * 100), MonthOf(from, series)].Value
                    : text["PartOf" + part, MonthOf(from, series)].Value;
            case "UpSince":
                var times = Math.Round(finding.Amount);
                return finding.Amount is > 1.92 and < 2.1 ? text["Twice", MonthOf(from, series)].Value
                    : times >= 3 && Math.Abs(finding.Amount / times - 1) < 0.06 ? text["Times", times.ToString("N0", CultureInfo.InvariantCulture), MonthOf(from, series)].Value
                    : finding.Amount >= 3 ? text["TimesAbout", finding.Amount.ToString("N1", CultureInfo.InvariantCulture), MonthOf(from, series)].Value
                    : text["UpSince", Size((finding.Amount - 1) * 100), MonthOf(from, series)].Value;
            case "FellInADay" or "JumpedInADay":
                return text[finding.TextKey, Size(finding.Amount), LongDay(to)].Value;
            case "FellAndCameBack" or "RoseAndLostIt":
                return text[finding.TextKey, Size(finding.Amount), finding.To - finding.From].Value;
            case "WeeksUp" or "WeeksDown":
                return text[finding.TextKey, finding.Amount.ToString("N0", CultureInfo.InvariantCulture)].Value;
            case "Still":
                return text["Still", Span(series)].Value;
            default:
                return text[finding.TextKey, Size(finding.Amount), Span(series)].Value;
        }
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
            text[isInGame ? "CheaperIn" : "CheaperAt", Size(saved), rows[0].MarketplaceName, rows[^1].MarketplaceName].Value,
            text[isInGame ? "MarketsInGame" : "Markets"].Value,
            Math.Min(82, 22 + saved * 0.9),
            AnalyticsDrawing.Rows([.. rows.Select((row, place) => new AnalyticsDrawing.Row(row.MarketplaceName, null, 0, row.Price / rows[^1].Price * 100, Money(row.Price), place == 0 ? text["Cheapest"].Value : "+" + Size((row.Price / rows[0].Price - 1) * 100), place == 0 ? "is-lit" : "is-plain"))], "bars"));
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

        var heading = times >= 2
            ? text["VersionTimes", dearest.Variant.Label, times.ToString(times >= 10 ? "N0" : "0.#", CultureInfo.InvariantCulture), cheapest.Variant.Label]
            : text["VersionMore", dearest.Variant.Label, Size((times - 1) * 100), cheapest.Variant.Label];
        return new AnalyticsPanel(
            "versions",
            heading.Value,
            text["Versions"].Value,
            Math.Min(58, 22 + 12 * Math.Log2(times)),
            AnalyticsDrawing.Rows([.. rows.Select(row => new AnalyticsDrawing.Row(row.Variant.Label, null, 0, row.Price / dearest.Price * 100, Money(row.Price), null, row.Variant.Identifier == context.SelectedVariant?.Identifier ? "is-lit" : "is-plain"))], "bars"));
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
            text[best.IsDearer ? "OneCosts" : "SoManyBuy", count, best.IsDearer ? best.Known.Name : name, best.IsDearer ? name : best.Known.Name].Value,
            text["Pieces", Money((double)best.Known.Price), best.Known.Name].Value,
            best.Known.Path == money ? 64 : best.IsDearer ? 46 : 34,
            null,
            IsWide: count > 40)
        {
            Pieces = new AnalyticsPieces(count, best.IsDearer ? known : ownPicture, best.IsDearer ? ownPicture : known, best.Known.Path),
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
        var largest = Math.Max(1, Math.Abs(most.Percent));
        return new AnalyticsPanel(
            "bought",
            text[most.Percent < 0 ? "BoughtLost" : "BoughtGained", text[most.Key].Value, Money(Math.Abs(series.Last - most.Then))].Value,
            text["Bought"].Value,
            Math.Min(60, 16 + Math.Abs(most.Percent) * 0.6),
            AnalyticsDrawing.Rows([.. rows.Select(row => new AnalyticsDrawing.Row(
                Capital(text[row.Key].Value),
                Money(row.Then),
                row.Percent >= 0 ? 50 : 50 - Math.Abs(row.Percent) / largest * 50,
                Math.Abs(row.Percent) / largest * 50,
                Signed(row.Percent),
                (row.Percent >= 0 ? "+" : "−") + Money(Math.Abs(series.Last - row.Then)),
                row.Percent >= 0 ? "up" : "down"))], "middle"));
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
            text[isFall ? "WorstMonth" : "BestMonth", Size(Math.Abs(told.Percent)), $"{told.Month.ToString("MMMM", CultureInfo.InvariantCulture)}"].Value,
            text["Months"].Value,
            20 + Math.Min(40, Math.Abs(told.Percent) * 0.8),
            AnalyticsDrawing.Bars([.. months.Select(month => new PlotBar(
                month.Month.ToString("MMM", CultureInfo.InvariantCulture),
                month.Percent,
                hasTexts ? BarText(month.Percent) : null,
                text["MonthReading", month.Month.ToString("MMMM", CultureInfo.InvariantCulture), Money(month.From), Money(month.To), Signed(month.Percent)].Value,
                month == told))], text["Months"].Value));
    }

    private AnalyticsPanel? EveryDay(PriceSeries series)
    {
        if (series.Changes.Count < Week)
        {
            return null;
        }

        var up = series.Changes.Count(change => change.Percent > 0.0001);
        var down = series.Changes.Count(change => change.Percent < -0.0001);
        var run = series.LongestRun();
        var length = Math.Abs(run.Length);
        var isStill = series.StillShare > Options.StillShareLimit;
        var heading = isStill ? text["StoodStill", series.Changes.Count - up - down, series.Changes.Count]
            : length >= 6 ? text[run.Length > 0 ? "RunUp" : "RunDown", length, MonthOf(series.Days[run.LastIndex].Date, series)]
            : text["UpAndDown", up, down];
        var sizes = series.Changes.Select(change => Math.Abs(change.Percent)).Where(size => size > 0.0001).Order().ToList();
        var strongest = sizes.Count == 0 ? 1 : Math.Max(0.1, sizes[(int)((sizes.Count - 1) * 0.9)]);
        return new AnalyticsPanel(
            "days",
            heading.Value,
            text["EveryDay", Size(strongest)].Value,
            isStill ? 12 : length >= 6 ? 14 + length * 1.8 : 20,
            AnalyticsDrawing.Calendar(series, strongest, text["EveryDay", Size(strongest)].Value, (day, change) => change is null
                ? text["DayUnread", LongDay(day.Date)].Value
                : text["DayReading", LongDay(day.Date), Money(day.Price), Signed(change.Percent)].Value,
                !isStill && length >= 6 ? new PlotBand(run.LastIndex - length, run.LastIndex) : null),
            IsWide: series.LastIndex > 200);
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
        var isApart = Math.Sign(mine) != Math.Sign(theirs) && Math.Abs(mine) >= 1 && Math.Abs(theirs) >= 1;
        var heading = isApart
            ? text[mine > 0 ? "UpWhileDown" : "DownWhileUp", Size(Math.Abs(mine)), partner.Name, Size(Math.Abs(theirs))]
            : Math.Abs(mine - theirs) < 1.5 ? text["MovedLike", partner.Name]
            : text[mine > theirs ? "DidBetter" : "DidWorse", partner.Name];
        return new AnalyticsPanel(
            "comparison",
            heading.Value,
            text["Compared", Span(shared.Count - 1)].Value,
            Math.Min(66, 18 + Math.Abs(mine - theirs) * 0.6 + (isApart ? 10 : 0)),
            drawing.Lines([new("own", own), new("other", other)], shared[0].Date, heading.Value, isPercent: true),
            IsWide: true)
        {
            Partners = partners,
            Legend = [("own", $"{name} {Signed(mine)}"), ("other", $"{partner.Name} {Signed(theirs)}")],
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
            text["Weekdays", DayName(cheapest), DayName(dearest)].Value,
            text["WeekdaysCaption", Size(agreement * 100)].Value,
            Math.Min(84, 46 + apart * 7) * Math.Min(1, agreement / 0.75),
            AnalyticsDrawing.Bars([.. usual.Select((value, day) => new PlotBar(
                DayName(day)[..3],
                value,
                (value > 0 ? "+" : value < 0 ? "−" : string.Empty) + Math.Abs(value).ToString(apart < 1 ? "0.00" : "0.0", CultureInfo.InvariantCulture) + "%",
                text[value >= 0 ? "WeekdayOver" : "WeekdayUnder", DayName(day), Math.Abs(value).ToString("0.00", CultureInfo.InvariantCulture)].Value,
                day == cheapest || day == dearest))], text["Weekdays", DayName(cheapest), DayName(dearest)].Value));
    }

    /// <summary>On how many days it stood at each price.</summary>
    private AnalyticsPanel? WhereItWas(PriceSeries series, AnalyticsDrawing drawing)
    {
        var low = series.Days[series.LowestIndex].Price;
        var high = series.Days[series.HighestIndex].Price;
        if (series.LastIndex < Options.FewestDaysForPatterns || high < low * 1.02)
        {
            return null;
        }

        // Steps of equal percent: an item that went from 1 to 100 has a story at both ends.
        var ratio = Math.Pow(high / low, 1.0 / PriceSteps);
        var days = new int[PriceSteps];
        int Place(double price) => Math.Clamp((int)Math.Floor(Math.Log(price / low) / Math.Log(ratio)), 0, PriceSteps - 1);
        foreach (var day in series.Days.Where(day => day.IsRead))
        {
            days[Place(day.Price)]++;
        }

        var most = Array.IndexOf(days, days.Max());
        var now = Place(series.Last);
        string At(int step)
        {
            var middle = low * Math.Pow(ratio, step + 0.5);
            return drawing.ScaleText(middle, middle * (ratio - 1) / 2);
        }

        return new AnalyticsPanel(
            "stood",
            text["MostDaysAt", days[most], Around(low, ratio, most, drawing)].Value,
            text["DaysAtPrice"].Value,
            16,
            AnalyticsDrawing.Rows([.. Enumerable.Range(0, PriceSteps).Reverse().Select(step => new AnalyticsDrawing.Row(
                At(step), null, 0, 100.0 * days[step] / days[most],
                step == now ? text["DaysNow", days[step]].Value : days[step] == 0 ? string.Empty : text[days[step] == 1 ? "OneDay" : "Days", days[step]].Value,
                null, step == now ? "is-lit" : "is-plain"))], "narrow"));
    }

    private static string Around(double low, double ratio, int step, AnalyticsDrawing drawing)
    {
        double from = low * Math.Pow(ratio, step), to = from * ratio;
        return drawing.ScaleText(from, to - from) + " and " + drawing.ScaleText(to, to - from);
    }

    private AnalyticsPanel? WeekSizes(PriceSeries series)
    {
        const int Steps = 15;
        var weeks = series.WeekChanges();
        if (series.LastIndex < Options.FewestDaysForPatterns || weeks.Count < Month)
        {
            return null;
        }

        var sizes = weeks.Select(Math.Abs).Order().ToList();
        var usual = PriceSeries.Median(sizes);
        if (usual < 0.05)
        {
            return null;
        }

        var end = Math.Max(0.5, sizes[(int)((sizes.Count - 1) * 0.96)]);
        var wide = 2 * end / Steps;
        int Place(double change) => Math.Clamp((int)Math.Floor((change + end) / wide), 0, Steps - 1);
        var counts = new int[Steps];
        foreach (var week in weeks)
        {
            counts[Place(week)]++;
        }

        var latest = weeks[^1];
        var smaller = 100.0 * weeks.Count(week => Math.Abs(week) < Math.Abs(latest)) / weeks.Count;
        var isRare = smaller >= 95 && Math.Abs(latest) >= 3;
        var now = Place(latest);
        return new AnalyticsPanel(
            "weeks",
            isRare ? text["RareWeek", Signed(latest), Size(smaller)].Value : text["UsualWeek", Size(usual)].Value,
            text["Weeks", Signed(latest)].Value,
            isRare ? 44 + Math.Min(24, Math.Abs(latest)) : 15 + Math.Min(20, usual),
            AnalyticsDrawing.Bars([.. counts.Select((count, step) =>
            {
                double from = -end + step * wide, to = from + wide;
                var share = Size(100.0 * count / weeks.Count);
                return new PlotBar(
                    string.Empty, 100.0 * count / weeks.Count, step == now ? text["ThisWeek"].Value : null,
                    step == 0 ? text["WeeksBelow", Signed(to), share].Value : step == Steps - 1 ? text["WeeksAbove", Signed(from), share].Value : text["WeeksBetween", Signed(from), Signed(to), share].Value,
                    step == now, from < 0 && to > 0 ? "still" : from >= 0 ? "up" : "down");
            })], text["Weeks", Signed(latest)].Value, [Signed(-end), "0%", Signed(end)]));
    }

    private AnalyticsPanel? FromTheTop(PriceSeries series, AnalyticsDrawing drawing)
    {
        if (series.LastIndex < Options.FewestDaysForPatterns)
        {
            return null;
        }

        var top = 0.0;
        List<double> below = [.. series.Days.Select(day => (day.Price / (top = Math.Max(top, day.Price)) - 1) * 100)];
        if (below.Min() > -2)
        {
            return null;
        }

        var high = series.Days[series.HighestIndex];
        var now = below[^1];
        return new AnalyticsPanel(
            "top",
            now > -0.05 ? text["AtTheTop"].Value : text["UnderTheTop", Size(-now), Day(high.Date)].Value,
            text["FromTheTop"].Value,
            17,
            drawing.Lines([new("down", below)], series.Days[0].Date, text["FromTheTop"].Value, isPercent: true, ceiling: 0, area: "down"));
    }

    private List<AnalyticsNeighbour> Neighbours(ItemPageReadModel item)
    {
        var near = item.RelatedItems
            .Where(related => related.Group == ItemPageRelatedItemGroup.NearestPrice && related.ReferencePrice is not null && ItemDrawing.RealPicture(related.ImageSourceUrl) is not null)
            .OrderBy(related => related.ReferencePrice!.Amount)
            .Take(6)
            .Select(related => new AnalyticsNeighbour(GameHubItemReader.ShortName(related.Name), ItemPageBodyBuilder.ItemPath(item.Game.Slug, related.Slug), related.ImageSourceUrl, formatter.FormatPrice(related.ReferencePrice!.Amount)))
            .ToList();
        return near.Count > 2 ? near : [];
    }

    private string Note(PriceSeries series)
    {
        var unread = series.Days.Where(day => !day.IsRead).ToList();
        return text["Note", Day(series.Days[0].Date)].Value + (unread.Count == 0 ? string.Empty
            : " " + (unread.Count <= 3 ? text["NoteUnread", string.Join(", ", unread.Select(day => Day(day.Date)))].Value : text["NoteUnreadMany", unread.Count].Value));
    }

    private static string Address(string path, string key, int? days, string? kind)
    {
        List<string> parameters = [];
        if (days is Month or Quarter)
        {
            parameters.Add(Components.PriceChart.ChartRangeLinks.RangeParameter + "=" + days.Value.ToString(CultureInfo.InvariantCulture) + "-days");
        }

        if (kind is not null)
        {
            parameters.Add(ItemAnalyticsModel.KindParameter + "=" + kind);
        }

        return path + (parameters.Count == 0 ? string.Empty : (path.Contains('?', StringComparison.Ordinal) ? "&" : "?") + string.Join('&', parameters)) + "#" + key;
    }

    /// <summary>The price in full, and from a million on in three digits: "1.39B gp".</summary>
    private string Money(double price)
    {
        var format = formatter.PageNumberFormat;
        return format.IsCopper || price < 1e6 ? formatter.FormatCompactPrice((decimal)price) : new AnalyticsDrawing(format).ScaleText(price, price / 100) + format.Suffix;
    }

    private string Signed(double percent) => (percent > 0 ? "+" : percent < 0 ? "−" : string.Empty) + Size(Math.Abs(percent));

    /// <summary>"8.6%" and "38%": a decimal on 38 says nothing more.</summary>
    private static string Size(double percent) => percent.ToString(percent >= 9.95 ? "N0" : "0.0", CultureInfo.InvariantCulture) + "%";

    private static string BarText(double percent) =>
        Math.Abs(percent) < 0.05 ? "0" : (percent > 0 ? "+" : "−") + Math.Abs(percent).ToString(Math.Abs(percent) >= 9.95 ? "0" : "0.0", CultureInfo.InvariantCulture);

    private string Span(PriceSeries series) => Span(series.LastIndex);

    private string Span(int days) => days >= YearFrom ? text["AYear"].Value : text["Days", days].Value;

    /// <summary>"March", with its year when the last such month is another one.</summary>
    private static string MonthOf(DateOnly date, PriceSeries series) =>
        date.ToString(series.Days[^1].Date.DayNumber - date.DayNumber > 330 ? "MMMM yyyy" : "MMMM", CultureInfo.InvariantCulture);

    private static string Day(DateOnly date) => date.ToString("d MMM", CultureInfo.InvariantCulture);

    private static string LongDay(DateOnly date) => date.ToString("d MMMM", CultureInfo.InvariantCulture);

    private static string DayName(int place) => CultureInfo.InvariantCulture.DateTimeFormat.GetDayName((DayOfWeek)((place + 1) % Week));

    private static string Capital(string words) => char.ToUpperInvariant(words[0]) + words[1..];
}
