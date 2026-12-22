using System.Globalization;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.TradingCardDetails;

/// <summary>The editions or finishes of one card side by side, with the price of each and the gap between the cheapest and the dearest. Null for a card with one price.</summary>
public sealed class TradingCardEditionsSection(
    IStringLocalizer<TradingCardEditionsSection> text,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour) : IPageSection<ItemPageContext>
{
    /// <summary>From here on the gap is also told as "times the price"; below it the difference says enough.</summary>
    private const decimal MinimumRatio = 1.5m;

    public int Order => 340;

    public string PartialPath => "~/Pages/Items/TradingCardDetails/_TradingCardEditions.cshtml";

    public ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var item = context.Item;
        if (!TradingCardGames.Contains(item.Game.Slug))
        {
            return ValueTask.FromResult<object?>(null);
        }

        var priced = item.Variants
            .Where(variant => variant.ReferencePrice is { Amount: > 0m })
            .Select(variant => (variant.Label, variant.ReferencePrice!.Amount))
            .ToList();
        if (priced.Count < 2)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var lowest = priced.MinBy(variant => variant.Amount);
        var highest = priced.MaxBy(variant => variant.Amount);
        object model = new TradingCardEditionsModel(
            text.ForGame("Heading", item.Game.Slug),
            DescribeGap(lowest, highest),
            [.. priced.Select(variant => new TradingCardEdition(variant.Label, formatter.FormatPrice(variant.Amount)))],
            ItemTintColour.AttributeValue(pictureColour.GetHueStep(item.Item.ImageSourceUrl, item.Game.Slug)));
        return ValueTask.FromResult<object?>(model);
    }

    private string? DescribeGap((string Label, decimal Amount) lowest, (string Label, decimal Amount) highest)
    {
        if (highest.Amount == lowest.Amount)
        {
            return null;
        }

        var difference = formatter.FormatPrice(highest.Amount - lowest.Amount);
        var ratio = highest.Amount / lowest.Amount;
        return ratio < MinimumRatio
            ? text["Gap", highest.Label, difference, lowest.Label].Value
            : text["GapWithRatio", highest.Label, difference, lowest.Label, ratio.ToString(ratio < 10m ? "0.#" : "0", CultureInfo.InvariantCulture)].Value;
    }
}

/// <summary>The model of <c>_TradingCardEditions.cshtml</c>.</summary>
public sealed record TradingCardEditionsModel(string Heading, string? GapText, IReadOnlyList<TradingCardEdition> Editions, string? Tint);

/// <summary>One edition or finish with its price, ready to print.</summary>
public sealed record TradingCardEdition(string Label, string PriceText);
