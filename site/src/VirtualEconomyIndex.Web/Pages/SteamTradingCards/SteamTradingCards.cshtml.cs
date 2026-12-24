using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Calculators.Shared;
using VirtualEconomyIndex.Domain.Calculators.SteamMarketFee;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.SteamTradingCards;

/// <summary>One card on the page. <paramref name="SellerReceives"/> is what is left after the fees of Steam; null for a card that can no longer be sold.</summary>
public sealed record SteamTradingCardTile(string Name, string Picture, decimal Price, decimal? SellerReceives, string? MarketUrl);

/// <summary>One sale in the comparison.</summary>
public sealed record SteamSaleRow(SteamSaleSeries Series, string Path, string LinePoints, bool IsShown);

/// <summary>
/// <c>/steam-trading-cards/</c>: what the cards of the newest seasonal sale of Steam cost, and on which day of earlier sales they
/// were worth most. <c>/steam-trading-cards/{sale}/</c> shows the cards of an earlier sale.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class SteamTradingCardsModel(
    SteamTradingCardPriceStore store,
    IOptions<SteamTradingCardOptions> options,
    IOptions<SteamMarketFeeOptions> feeOptions,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter formatter,
    TimeProvider timeProvider,
    IStringLocalizer<SteamTradingCardsModel> text) : PublicPageModel
{
    public const string PagePath = "/steam-trading-cards/";
    public const string PageType = "Tool";
    public const int LineWidth = 160;
    public const int LineHeight = 32;

    private const int LinePadding = 2;

    public IStringLocalizer<SteamTradingCardsModel> Text => text;

    public SteamSaleSeries Series { get; private set; } = null!;

    /// <summary>Whether this is the page of the newest sale.</summary>
    public bool IsNewest { get; private set; }

    /// <summary>Whether the cards can still be sold.</summary>
    public bool CanBeSold { get; private set; }

    public IReadOnlyList<SteamTradingCardTile> Cards { get; private set; } = [];

    public IReadOnlyList<SteamSaleRow> Sales { get; private set; } = [];

    public DateTimeOffset UpdatedAt { get; private set; }

    public int BadgeExperience => options.Value.BadgeExperience;

    /// <summary>The sales that have ended, and in how many of them a full set cost most in the first days.</summary>
    public (int Early, int All) EndedSales { get; private set; }

    public int EarlyDays => options.Value.EarlyDays;

    public static string PathOf(SteamSaleOptions sale, SteamTradingCardOptions options)
    {
        ArgumentNullException.ThrowIfNull(sale);
        ArgumentNullException.ThrowIfNull(options);
        return ReferenceEquals(sale, options.Sales[0]) ? PagePath : $"{PagePath}{sale.Slug}/";
    }

    public IActionResult OnGet(string? saleSlug)
    {
        var sale = saleSlug is null ? options.Value.Sales[0] : options.Value.Sales.Find(candidate => candidate.Slug == saleSlug);
        if (sale is null)
        {
            return NotFound();
        }

        IsNewest = ReferenceEquals(sale, options.Value.Sales[0]);
        if (IsNewest && saleSlug is not null)
        {
            return Redirect(PagePath);
        }

        var all = options.Value.Sales.Select(candidate => SteamSaleSeries.Create(candidate, store.Find)).OfType<SteamSaleSeries>().ToList();
        if (all.Find(series => ReferenceEquals(series.Sale, sale)) is not { } shown)
        {
            return NotFound();
        }

        Series = shown;
        CanBeSold = sale.CardsExpireOn >= DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        Cards = [.. sale.Cards.Select(card => TileOf(sale, card))];
        UpdatedAt = new DateTimeOffset(DateTime.SpecifyKind(sale.Cards.Min(card => store.Find(sale.MarketNameOf(card))!.ReadAtUtc), DateTimeKind.Utc));
        var longest = all.Max(series => series.DayNumberOf(series.Last));
        Sales = [.. all.Select(series => new SteamSaleRow(series, PathOf(series.Sale, options.Value), LineOf(series, longest), ReferenceEquals(series, shown)))];
        var ended = all.Where(series => series.EndOfSale is not null).ToList();
        EndedSales = (ended.Count(series => series.DayNumberOf(series.Best) <= EarlyDays), ended.Count);
        FillMetadata(sale);
        return Page();
    }

    public string DateOf(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    private SteamTradingCardTile TileOf(SteamSaleOptions sale, SteamTradingCardEntryOptions card)
    {
        var marketName = sale.MarketNameOf(card);
        var price = store.Find(marketName)!.Days[^1].Price;
        var cents = CentRounding.RoundHalfUp(price * 100m);
        var rates = feeOptions.Value.ToRates();
        return new SteamTradingCardTile(
            card.Name,
            card.Picture,
            price,
            CanBeSold && cents >= SteamMarketFeeCalculator.MinimumBuyerPriceCents(rates) ? SteamMarketFeeCalculator.FromBuyerPrice(cents, rates).SellerReceivesCents / 100m : null,
            CanBeSold ? $"https://steamcommunity.com/market/listings/{options.Value.SourceGameKey}/{Uri.EscapeDataString(marketName)}" : null);
    }

    /// <summary>Every line covers the same days, so that the same day of two sales stands on the same place.</summary>
    private static string LineOf(SteamSaleSeries series, int dayCount)
    {
        var (low, high) = (series.Days.Min(day => day.SetPrice), series.Days.Max(day => day.SetPrice));
        return string.Join(' ', series.Days.Select(day =>
        {
            var x = LinePadding + ((decimal)(series.DayNumberOf(day) - 1) / Math.Max(1, dayCount - 1) * (LineWidth - (2 * LinePadding)));
            var y = high == low ? LineHeight / 2m : LinePadding + ((high - day.SetPrice) / (high - low) * (LineHeight - (2 * LinePadding)));
            return string.Create(CultureInfo.InvariantCulture, $"{x:0.#},{y:0.#}");
        }));
    }

    private void FillMetadata(SteamSaleOptions sale)
    {
        this.SetPageType(PageType);
        var kind = IsNewest ? "Newest" : "Earlier";
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text[kind + ".PageTitle", sale.Name].Value);
        Metadata.Description = text[
            kind + ".PageDescription",
            sale.Name,
            formatter.FormatPrice(Cards.Min(card => card.Price)),
            formatter.FormatPrice(Cards.Max(card => card.Price)),
            formatter.FormatPrice(Series.Last.SetPrice),
            formatter.FormatPrice(Series.Best.SetPrice),
            DateOf(Series.Best.Date)].Value;
        Metadata.CanonicalPath = PathOf(sale, options.Value);
        Metadata.IndexState = IndexState.Indexable;
        Metadata.ContentModifiedAtUtc = UpdatedAt.UtcDateTime;
        Metadata.Breadcrumb = IsNewest
            ? [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Name"].Value, null)]
            : [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Name"].Value, PagePath), new BreadcrumbEntry(sale.Name, null)];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        Metadata.OpenGraph.Card = new PageShareCard(text["ShareCardTitle", sale.Name].Value, Cards.Select(card => formatter.Priced(card.Picture, card.Price)));
    }
}
