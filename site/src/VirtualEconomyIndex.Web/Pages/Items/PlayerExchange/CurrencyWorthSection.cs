using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Games.CurrencyLadder;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PlayerExchange;

/// <summary>What an item is worth in the other currencies players pay with, in a game whose currencies are items themselves.</summary>
public sealed class CurrencyWorthSection(
    IMarketMapQuery marketMapQuery,
    IOptions<CurrencyLadderOptions> ladders,
    IOptions<PlayerExchangeOptions> options,
    IDisplayFormatter formatter,
    IStringLocalizer<PlayerExchangeSection> text) : IPageSection<ItemPageContext>
{
    /// <summary>A smaller part of a currency than this is told the other way round: how many pieces make one.</summary>
    private const decimal SmallestAmount = 1m;

    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("en-US");

    public int Order => 551;

    public string PartialPath => "~/Pages/Items/PlayerExchange/_PieceReckoner.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (!ladders.Value.Games.TryGetValue(item.Game.Slug, out var ladder)
            || context.SelectedVariant is not { LowestPrice: not null, ReferencePrice.Amount: > 0m and var price })
        {
            return null;
        }

        var currencies = (await marketMapQuery.GetAsync(item.Game.Slug, ladders.Value.ItemReadCount, cancellationToken))
            .Where(currency => currency.Name != item.Item.Name && currency.Name != ladder.Unit && currency.Price.Amount > 0m
                && options.Value.WorthInCurrencies.Contains(currency.Name) && ladder.Plurals.ContainsKey(currency.Name))
            .OrderByDescending(currency => currency.Name == ladder.ComparedWith)
            .ThenByDescending(currency => currency.Price.Amount)
            .ToList();
        if (currencies.Count == 0)
        {
            return null;
        }

        var lines = currencies.Select(currency => Line(price / currency.Price.Amount, currency.Name, ladder.Plurals[currency.Name], 2))
            .Append(new PieceReckonerLine(ladder.Plurals.GetValueOrDefault(ladder.Unit, ladder.Unit), price, formatter.FormatPrice(price), null, formatter.PageNumberFormat))
            .ToList();
        var first = currencies[0];
        var worth = price / first.Price.Amount;
        var action = worth >= SmallestAmount
            ? new ItemFrontAction(text["WorthAction", CurrencyLadderSection.FormatAmount(worth), ladder.Plurals[first.Name]].Value, text["WorthActionNote"].Value, PieceReckonerModel.HeadingIdentifier)
            : new ItemFrontAction(text["PiecesAction", CurrencyLadderSection.FormatAmount(1m / worth), first.Name].Value, text["PiecesActionNote"].Value, PieceReckonerModel.HeadingIdentifier);
        return new PieceReckonerModel(text["WorthHeading"].Value, options.Value.MaximumPieces, null, lines, [action]);
    }

    private static PieceReckonerLine Line(decimal amount, string name, string plural, int decimals) =>
        new(plural, amount, amount.ToString(amount < 1m ? "0.####" : "#,0.##", Culture), null, new StageNumberFormat(Decimals: decimals));
}
