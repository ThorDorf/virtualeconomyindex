using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;
using VirtualEconomyIndex.Web.Seo.Patterns;

namespace VirtualEconomyIndex.Web.Pages.Games.CurrencyExchange;

/// <summary>Builds the opening of the currency list of a game whose players pay with many currencies, such as Path of Exile.</summary>
public sealed class CurrencyExchangeBuilder(
    IMarketMapQuery marketMapQuery,
    IGameListQuery gameListQuery,
    IOptions<CurrencyLadderOptions> options,
    IItemPictureColour pictureColour,
    LeagueNames leagues,
    IStringLocalizer<CurrencyExchangeModel> text)
{
    private const decimal MaximumAmount = 1_000_000_000m;
    private const decimal WholeAmountStart = 1000m;
    private const int SmallAmountFigures = 3;
    private const int MaximumTitleLength = 60;

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    /// <summary>The exchange, or null when this list of this game has none or the two currencies it opens with have no price.</summary>
    public async Task<CurrencyExchangeModel?> BuildAsync(
        string gameSlug,
        string categoryPath,
        string heading,
        IReadOnlyList<BreadcrumbItem> trail,
        IQueryCollection query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (!options.Value.Games.TryGetValue(gameSlug, out var game) || game.CategoryPath != categoryPath)
        {
            return null;
        }

        var items = await marketMapQuery.GetAsync(gameSlug, options.Value.ItemReadCount, cancellationToken);
        var currencies = items
            .Where(item => item.CategoryPath == categoryPath && item.Name != game.Unit && item.Price.Amount > 0m)
            .Select(item => new ExchangeCurrency(item.Name, item.PagePath, item.ImageSourceUrl, pictureColour.GetHueStep(item.ImageSourceUrl, gameSlug), item.Price.Amount, item.ChangePercent7Days))
            .Append(new ExchangeCurrency(game.Unit, null, game.UnitPicture, pictureColour.GetHueStep(game.UnitPicture, gameSlug), 1m))
            .ToList();
        ExchangeCurrency? Find(string? name) => currencies.FirstOrDefault(currency => currency.Name == name);
        if (items.Count == 0 || Find(game.ComparedWith) is not { } first || Find(game.Unit) is not { } unit)
        {
            return null;
        }

        var amount = decimal.TryParse(query[CurrencyExchangeModel.AmountField], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var asked) && asked is > 0m and <= MaximumAmount
            ? asked
            : 1m;
        var path = PathOf(gameSlug, categoryPath);
        var games = (await gameListQuery.GetAsync(cancellationToken)).Games
            .Where(candidate => options.Value.Games.ContainsKey(candidate.Slug))
            .OrderBy(candidate => candidate.Slug, StringComparer.Ordinal)
            .ToList();
        return new CurrencyExchangeModel(
            heading,
            games.First(candidate => candidate.Slug == gameSlug).ShortName,
            leagues.Of(gameSlug),
            game.Plurals.GetValueOrDefault(game.Unit, game.Unit),
            trail,
            [.. games.Select(candidate => new ChoiceItem(candidate.Name, PathOf(candidate.Slug, options.Value.Games[candidate.Slug].CategoryPath), candidate.Slug == gameSlug))],
            path,
            [.. currencies.Where(currency => game.Plurals.ContainsKey(currency.Name)).OrderByDescending(currency => currency.Price)],
            [.. currencies.Where(currency => !game.Plurals.ContainsKey(currency.Name)).OrderBy(currency => currency.Name, StringComparer.Ordinal)],
            first,
            Find(query[CurrencyExchangeModel.GivenField]) ?? first,
            Find(query[CurrencyExchangeModel.WantedField]) ?? unit,
            amount,
            new DateTimeOffset(items.Max(item => item.Price.ObservedAtUtc)));
    }

    /// <summary>The title of the page for a search result, with the league when it fits.</summary>
    public string TitleOf(CurrencyExchangeModel exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        var title = text["TitleWithLeague", exchange.GameTag, exchange.League].Value;
        return title.Length <= MaximumTitleLength ? title : text["Title", exchange.GameTag].Value;
    }

    /// <summary>The description for a search result; it answers the question with today's rate of the best-known currency.</summary>
    public string DescriptionOf(CurrencyExchangeModel exchange)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        return text[
            "Description",
            exchange.Known.Name,
            FormatAmount(exchange.Known.Price),
            exchange.Unit,
            exchange.League,
            exchange.GameTag,
            exchange.WellKnown.Count + exchange.Others.Count - 1].Value;
    }

    /// <summary>Two decimals, none from a thousand on, and three figures of an amount below one; the script rounds the same way.</summary>
    internal static string FormatAmount(decimal amount)
    {
        if (amount >= 1m)
        {
            return amount.ToString(amount >= WholeAmountStart ? "#,0" : "0.##", Culture);
        }

        var decimals = amount <= 0m ? 0 : (int)Math.Ceiling(-Math.Log10((double)amount)) + SmallAmountFigures - 1;
        return amount.ToString("0." + new string('#', Math.Min(decimals, 20)), Culture);
    }

    private static string PathOf(string gameSlug, string categoryPath) => "/" + gameSlug + "/" + categoryPath + "/";
}
