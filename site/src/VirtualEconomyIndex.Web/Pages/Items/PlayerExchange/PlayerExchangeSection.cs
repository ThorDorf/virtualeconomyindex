using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.LastingFlips;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.PlayerExchange;

/// <summary>
/// What a player keeps who sells now, pays who buys now, and earns with a flip, in a game with one exchange that names its highest
/// buy price. The tax of the game is taken off.
/// </summary>
public sealed class PlayerExchangeSection(
    IDisplayFormatter formatter,
    IStringLocalizer<PlayerExchangeSection> text,
    IOptions<PlayerExchangeOptions> options,
    IOptions<LastingFlipsOptions> flipOptions,
    LastingFlipsFeed flipsFeed,
    LastingFlipsBuilder flipsBuilder) : IPageSection<ItemPageContext>
{
    private const decimal ShortAmountStart = 10_000_000m;

    public int Order => 551;

    public string PartialPath => "~/Pages/Items/PlayerExchange/_PieceReckoner.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (!options.Value.Games.TryGetValue(item.Game.Slug, out var game)
            || context.Comparison?.Rows is not [{ ListedAsk.Amount: > 0m and var ask, HighestBuyOrderPrice.Amount: > 0m and var bid }])
        {
            return null;
        }

        var tax = game.TaxOf(item.Item.Slug);
        var format = formatter.PageNumberFormat;
        var kept = tax.After(bid);
        var saleNote = tax.On(bid) > 0m
            ? text.ForGame("SellNote", item.Game.Slug, formatter.FormatPrice(bid), formatter.FormatPrice(tax.On(bid))).ToString()
            : text.ForGame("SellNoteWithoutTax", item.Game.Slug, formatter.FormatPrice(bid));
        var lines = new List<PieceReckonerLine>
        {
            new(text["Sell"].Value, kept, formatter.FormatPrice(kept), saleNote, format),
            new(text["Buy"].Value, ask, formatter.FormatPrice(ask), text.ForGame("BuyNote", item.Game.Slug), format),
        };

        // Two single trades change the sign of a flip within minutes; where the hours are known, only they speak.
        FlipRecordContent? flip = null;
        if (flipOptions.Value.Games.ContainsKey(item.Game.Slug))
        {
            if (await flipsFeed.GetAsync(item.Game.Slug, cancellationToken) is { } snapshot
                && snapshot.ByPagePath.TryGetValue(ItemPageBodyBuilder.ItemPath(item.Game.Slug, item.Item.Slug), out var record)
                && record.TypicalProfit is { } typical)
            {
                lines.Add(new(text["Flip"].Value, typical, formatter.FormatSignedAmount(typical), text["FlipNoteTypical"].Value, format, IsProfit: true));
                var withoutTrades = record.HourlyProfits.Count - record.PricedHours;
                flip = new FlipRecordContent(
                    text["FlipHeld", record.ProfitableHours, record.HourlyProfits.Count].Value,
                    FlipHours.Of(record, snapshot.EndUtc, formatter),
                    snapshot.EndUtc.ToString("HH:mm", CultureInfo.InvariantCulture) + " UTC",
                    withoutTrades == 0 ? null : text[withoutTrades == 1 ? "FlipGap" : "FlipGaps", withoutTrades].Value,
                    flipsBuilder.PathOf(item.Game.Slug));
            }
        }
        else if (Math.Abs(ask - bid) <= ask * options.Value.MaximumFlipSharePercent / 100m)
        {
            var profit = tax.FlipProfit(bid, ask);
            lines.Add(new(text["Flip"].Value, profit, formatter.FormatSignedAmount(profit), text.ForGame("FlipNote", item.Game.Slug, formatter.FormatPrice(bid), formatter.FormatPrice(ask)), format, IsProfit: true));
        }

        var attributes = GameAttributeSerializer.Deserialize<PlayerExchangeItemAttributes>(item.Item.AttributesJson);
        if (attributes?.HighAlchemyValue is { } alchemy && alchemy >= ask * options.Value.MinimumAlchemySharePercent / 100m)
        {
            lines.Add(new(text["Alchemy"].Value, alchemy, formatter.FormatPrice(alchemy), text["AlchemyNote"].Value, format));
        }

        // One piece in four hours leaves nothing to choose.
        var limit = attributes?.BuyLimit;
        var facts = new List<ItemFrontFact> { new(text["SellFact"].Value, Short(bid)) };
        if (context.Comparison.Rows[0].SalesCountLast24Hours is > 0 and var traded)
        {
            facts.Add(new(text["TradedFact"].Value, formatter.FormatCount(traded, CountContext.Tile)));
        }

        if (limit is not null)
        {
            facts.Add(new(text["BuyLimitFact"].Value, formatter.FormatCount(limit.Value, CountContext.Table)));
        }

        if (attributes?.HighAlchemyValue is > 0 and var gives)
        {
            facts.Add(new(text["AlchemyFact"].Value, Short(gives)));
        }

        return new PieceReckonerModel(
            text["Heading"].Value,
            limit ?? game.MaximumPieces ?? options.Value.MaximumPieces,
            limit is null ? null : text["BuyLimit", formatter.FormatCount(limit.Value, CountContext.Table)].Value,
            lines,
            facts,
            flip);
    }

    /// <summary>Ten figures do not fit in a cell.</summary>
    private string Short(decimal amount) => Math.Abs(amount) < ShortAmountStart ? formatter.FormatPrice(amount) : formatter.FormatMarketValue(amount);
}

/// <summary>The two facts of a RuneScape item that matter to a trader; an item of another game has neither.</summary>
public sealed record PlayerExchangeItemAttributes(int? BuyLimit, int? HighAlchemyValue) : IItemAttributes;
