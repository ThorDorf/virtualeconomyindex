using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.TradingCard;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Worker.Jobs.MagicTheGatheringPrintingsJob;

namespace VirtualEconomyIndex.Web.Pages.Items.MagicPrintings;

/// <summary>What the same Magic card costs in its other printings, the cheapest first. Null for every other game and for a card with one printing.</summary>
public sealed class MagicPrintingsSection(
    MagicTheGatheringPrintingStore store,
    TradingCardFactory tradingCards,
    IDisplayFormatter formatter,
    IStringLocalizer<MagicPrintingsSection> text) : IPageSection<ItemPageContext>
{
    private const string GameSlug = "mtg";

    /// <summary>A smaller difference between the dearest and the cheapest printing is not worth a sentence.</summary>
    private const decimal SmallestToldRatio = 2m;

    public int Order => 340;

    public string PartialPath => "~/Pages/Items/MagicPrintings/_MagicPrintings.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (item.Game.Slug != GameSlug
            || GameAttributeSerializer.Deserialize<MagicTheGatheringCard>(item.Item.AttributesJson) is not { } card
            || await store.ReadAsync(cancellationToken) is not { } prices
            || !prices.Cards.TryGetValue(card.OracleIdentifier, out var printings)
            || printings.Shown.Count < 2)
        {
            return null;
        }

        var followed = GameAttributeSerializer.Deserialize<MagicTheGatheringPrinting>(context.SelectedVariant?.AttributesJson)?.ScryfallIdentifier;
        var cards = printings.Shown
            .Select(printing => tradingCards.Create(item.Game.Slug, item.Item.AttributesJson, [], itemName: item.Item.Name, imageSourceUrl: printing.PictureAddress) is { } content
                ? content with
                {
                    SetName = printing.ReleaseYear is { } year ? text["Set", printing.SetName, year.ToString(CultureInfo.InvariantCulture)].Value : printing.SetName,
                    Edition = printing.ScryfallIdentifier == followed ? text["Followed"].Value : null,
                    PriceText = formatter.FormatPrice(printing.PriceUnitedStatesDollars),
                }
                : null)
            .OfType<TradingCardContent>()
            .ToList();
        if (cards.Count < 2)
        {
            return null;
        }

        var cheapest = printings.Shown[0].PriceUnitedStatesDollars;
        var dearest = printings.Shown[^1].PriceUnitedStatesDollars;
        var ratio = Math.Round(dearest / cheapest, MidpointRounding.AwayFromZero);
        var sentences = new List<string>();
        if (ratio >= SmallestToldRatio)
        {
            sentences.Add(text["Ratio", ratio.ToString("N0", CultureInfo.InvariantCulture)].Value);
        }

        if (printings.TotalCount > cards.Count)
        {
            sentences.Add(text["Spread", cards.Count].Value);
        }

        return new MagicPrintingsModel(
            text["Heading", printings.TotalCount, formatter.FormatPrice(cheapest), formatter.FormatPrice(dearest)].Value,
            sentences.Count == 0 ? null : string.Join(' ', sentences),
            cards);
    }
}

/// <summary>The model of <c>_MagicPrintings.cshtml</c>.</summary>
public sealed record MagicPrintingsModel(string Heading, string? Lead, IReadOnlyList<TradingCardContent> Cards);
