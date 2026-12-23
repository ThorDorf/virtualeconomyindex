using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Web.Components.DataTable;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;
using VirtualEconomyIndex.Web.Features.Content.ShortCodes;

namespace VirtualEconomyIndex.Web.Features.Content.TableShortCodes;

/// <summary>The parts every table source shares: text, columns, cells, the row limit and the source note.</summary>
public sealed class TableBlockFactory(
    IStringLocalizer<TableShortCodesModule> localizer,
    IDisplayFormatter formatter,
    InlineValueHtml values,
    CurrentPriceFilter priceFilter,
    IOptions<TableShortCodeOptions> options)
{
    private const decimal PercentPerRatio = 100m;

    public TableShortCodeOptions Options => options.Value;

    public string Text(string key, params object[] arguments) => localizer[key, arguments].Value;

    public string GameSlug(ShortCodeContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return string.IsNullOrWhiteSpace(context.GameSlug) ? options.Value.GameSlug : context.GameSlug;
    }

    /// <summary>The row count an author asked for, cut to the configured maximum; false when it is no positive whole number.</summary>
    public bool TryParseCount(string argument, out int count)
    {
        var isValid = int.TryParse(argument, NumberStyles.None, CultureInfo.InvariantCulture, out count) && count > 0;
        count = Math.Min(count, options.Value.MaximumRowCount);
        return isValid;
    }

    /// <summary>A text column whose header is the resource <c>Column</c> plus the key.</summary>
    public ColumnDefinition TextColumn(string key, int priority = 1) => new(key, Text("Column" + key), Priority: priority);

    public ColumnDefinition NumberColumn(string key, int priority = 1) => new(key, Text("Column" + key), Numeric: true, Priority: priority);

    /// <summary>Encoded text. Not an <see cref="HtmlContentBuilder"/>: a view empties one when it prints it, so a cell used twice would be blank.</summary>
    public IHtmlContent Plain(string text) => new HtmlString(HtmlEncoder.Default.Encode(text));

    /// <summary>The text alone when <paramref name="url"/> is null, for a page that is not served.</summary>
    public IHtmlContent Link(string text, string? url)
    {
        if (url is null)
        {
            return new HtmlContentBuilder().Append(text);
        }

        var anchor = new TagBuilder("a");
        anchor.Attributes["href"] = url;
        anchor.InnerHtml.Append(text);
        return anchor;
    }

    public IHtmlContent Money(PriceReadModel? price) => price is null ? formatter.MissingValueHtml() : values.Money(price);

    /// <summary>A calculated amount in dollars, such as an expected value; the source note of the table carries its date.</summary>
    public IHtmlContent Money(decimal? amount) => amount is null ? formatter.MissingValueHtml() : Plain(formatter.FormatPrice(amount));

    /// <summary>A large amount of game gold, such as "1.39B gp", which would not fit in a column in full.</summary>
    public IHtmlContent CompactMoney(decimal amount) => Plain(formatter.FormatCompactPrice(amount));

    public IHtmlContent Change(decimal? percent) => percent is null ? formatter.MissingValueHtml() : values.ChangePercent(percent);

    public IHtmlContent Percent(decimal percent) => values.SharePercent(percent);

    public IHtmlContent Ratio(decimal? ratio) => ratio is null ? formatter.MissingValueHtml() : values.SharePercent(ratio.Value * PercentPerRatio);

    /// <summary>The stored return ratio is value divided by cost; the return on investment is that minus 1 (case expected value methodology).</summary>
    public IHtmlContent ReturnOnInvestment(decimal? returnRatio) => Change((returnRatio - 1m) * PercentPerRatio);

    public IHtmlContent Count(long count) => Plain(formatter.FormatCount(count, CountContext.Table));

    public IHtmlContent Date(DateOnly? date) => date is null ? formatter.MissingValueHtml() : values.Date(date.Value);

    public bool IsStale(PriceReadModel? price) => price is not null && !priceFilter.IsCurrent(price.ObservedAtUtc);

    /// <summary>The source note with the newest of the observation times. The key names a sentence with one placeholder.</summary>
    public string SourceNote(string key, IEnumerable<DateTime?> observedAtUtc) =>
        observedAtUtc.Max() is { } newest
            ? Text(key, formatter.FormatDateTime(new DateTimeOffset(DateTime.SpecifyKind(newest, DateTimeKind.Utc))))
            : Text(key, formatter.FormatPrice(null));

    public string SourceNote(string key, DateOnly? date) =>
        Text(key, date is null ? formatter.FormatPrice(null) : formatter.FormatDate(new DateTimeOffset(date.Value.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)));

    public static DataTableRow Row(bool stale, params (string Key, IHtmlContent Content)[] cells) =>
        new(cells.ToDictionary(cell => cell.Key, cell => cell.Content, StringComparer.Ordinal), stale);
}
