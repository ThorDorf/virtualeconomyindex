using System.Globalization;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TagHelpers;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;

namespace VirtualEconomyIndex.Web.Features.Content.InlineShortCodes;

/// <summary>
/// The markup of every inline value (decision DATA-3). A money value is a <c>data</c> element whose <c>title</c> names the source
/// and the observation time; everything is HTML-encoded and every figure is formatted by <see cref="IDisplayFormatter"/>.
/// </summary>
public sealed class InlineValueHtml(IDisplayFormatter formatter, IStringLocalizer<InlineShortCodesModule> localizer)
{
    private const string DollarCode = "USD";

    /// <summary>A price of the read side; the source is the marketplace, or "Reference price" when the price has none.</summary>
    public IHtmlContent Money(PriceReadModel price)
    {
        ArgumentNullException.ThrowIfNull(price);
        var source = price.MarketplaceName ?? ReferencePriceSource;
        return Money(price.Amount, price.CurrencyCode, source, price.ObservedAtUtc);
    }

    /// <summary>A price followed by the name of the marketplace that asks it.</summary>
    public IHtmlContent MoneyOnMarketplace(PriceReadModel price)
    {
        ArgumentNullException.ThrowIfNull(price);
        if (price.MarketplaceName is null)
        {
            return Money(price);
        }

        return Compose("PriceOnMarketplace", Money(price), price.MarketplaceName);
    }

    public IHtmlContent Money(decimal amount, string currencyCode, string source, DateTime observedAtUtc) =>
        MoneyElement(amount, currencyCode, formatter.FormatPrice(amount, OwnCurrencyOfPage(currencyCode)), source, observedAtUtc);

    /// <summary>A market value such as <c>$4.21B</c>.</summary>
    public IHtmlContent MarketValue(decimal amount, string currencyCode, string source, DateTime observedAtUtc) =>
        MoneyElement(amount, currencyCode, formatter.FormatMarketValue(amount, OwnCurrencyOfPage(currencyCode)), source, observedAtUtc);

    public string ReferencePriceSource => localizer["ReferencePriceSource"].Value;

    public string CaseValuationSource => localizer["CaseValuationSource"].Value;

    public string MarketCapitalisationSource => localizer["MarketCapitalisationSource"].Value;

    public IHtmlContent ChangePercent(decimal? changePercent) => Encoded(formatter.FormatChangePercent(changePercent));

    public IHtmlContent SharePercent(decimal percent) => Encoded(formatter.FormatSharePercent(percent));

    public IHtmlContent Text(string text) => Encoded(text);

    /// <summary>The words that stand where a fee is not known.</summary>
    public IHtmlContent NotConfirmed => Encoded(localizer["NotConfirmed"].Value);

    public IHtmlContent IndexValue(decimal value) => Encoded(formatter.FormatIndexValue(value));

    public IHtmlContent Date(DateOnly date) =>
        Encoded(formatter.FormatDate(new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero)));

    public IHtmlContent Date(DateTimeOffset value) => Encoded(formatter.FormatDate(value));

    public IHtmlContent Count(long count) => Encoded(formatter.FormatCount(count, CountContext.Tile));

    /// <summary>The marketplace name as the anchor; the label of the link, when it has one, follows in brackets.</summary>
    public IHtmlContent MarketplaceLink(string marketplaceName, OutboundMarketplaceLink link)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(marketplaceName);
        ArgumentNullException.ThrowIfNull(link);

        var encoder = HtmlEncoder.Default;
        var anchor = new HtmlString(
            "<a href=\"" + encoder.Encode(link.Url) + "\" rel=\"" + encoder.Encode(link.Rel) + "\">" + encoder.Encode(marketplaceName) + "</a>");
        return link.LabelText is null ? anchor : Compose("LinkLabel", anchor, link.LabelText);
    }

    /// <summary>
    /// The read side names dollars for every game. In a text about a game with its own currency the amounts are in that currency,
    /// which the formatter knows: null.
    /// </summary>
    private string? OwnCurrencyOfPage(string currencyCode) =>
        !formatter.PricesAreConvertible && string.Equals(currencyCode, DollarCode, StringComparison.Ordinal) ? null : currencyCode;

    private HtmlString MoneyElement(decimal amount, string currencyCode, string text, string source, DateTime observedAtUtc)
    {
        var encoder = HtmlEncoder.Default;
        var invariant = formatter.FormatInvariantAmount(amount);
        var observedAt = formatter.FormatDateTime(new DateTimeOffset(DateTime.SpecifyKind(observedAtUtc, DateTimeKind.Utc)));
        var title = string.Format(CultureInfo.InvariantCulture, localizer["MoneyTitle"].Value, source, observedAt);
        var currencyAttribute = OwnCurrencyOfPage(currencyCode) is DollarCode
            ? " data-currency-amount=\"" + encoder.Encode(invariant) + "\""
            : string.Empty;
        return new HtmlString(
            "<data value=\"" + encoder.Encode(invariant) + "\"" + currencyAttribute + " title=\"" + encoder.Encode(title) + "\">"
            + (currencyCode == DisplayFormatter.CopperCode ? CoinTagHelper.Draw(encoder.Encode(text)) : encoder.Encode(text)) + "</data>");
    }

    private HtmlString Compose(string resourceKey, IHtmlContent first, string second)
    {
        var encoder = HtmlEncoder.Default;
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        first.WriteTo(writer, encoder);
        return new HtmlString(string.Format(CultureInfo.InvariantCulture, localizer[resourceKey].Value, writer.ToString(), encoder.Encode(second)));
    }

    private static HtmlString Encoded(string text) => new(HtmlEncoder.Default.Encode(text));
}
