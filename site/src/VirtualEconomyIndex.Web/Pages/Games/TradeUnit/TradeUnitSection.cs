using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.TradeUnits;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Games.TradeUnit;

/// <summary>The stage on the hub of the item that the players pay with: its price and its line (EXP-004).</summary>
public sealed class TradeUnitSection(
    IItemPageQuery itemPageQuery,
    IPriceHistoryQuery priceHistoryQuery,
    IDisplayFormatter formatter,
    IItemPictureColour pictureColour,
    IStringLocalizer<Features.TradeUnits.TradeUnit> text,
    IOptions<TradeUnitOptions> options,
    TimeProvider timeProvider) : IPageSection<GameHubContext>
{
    /// <summary>The numbers of units whose price the sentence names.</summary>
    private static readonly int[] Examples = [10, 100];

    /// <summary>Right after the opening of the hub.</summary>
    public int Order => 100;

    public string PartialPath => "~/Pages/Games/TradeUnit/_TradeUnit.cshtml";

    public async ValueTask<object?> BuildModelAsync(GameHubContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var gameSlug = context.Hub.Game.Slug;
        if (!options.Value.ItemSlugs.TryGetValue(gameSlug, out var itemSlug)
            || await itemPageQuery.GetAsync(gameSlug, itemSlug, cancellationToken) is not { } page
            || page.Variants.FirstOrDefault(variant => variant.Identifier == page.DefaultVariantIdentifier) is not { ReferencePrice: { } price } unit)
        {
            return null;
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var history = await priceHistoryQuery.GetAsync(
            unit.Identifier, null, nowUtc.Date.AddDays(-options.Value.HistoryDays), nowUtc, PriceHistoryGranularity.Daily, cancellationToken);
        return new StageContent(
            text["Name." + gameSlug].Value,
            Lead: text["Lead." + gameSlug, [.. Examples.Select(count => formatter.FormatPrice(price.Amount * count))]].Value,
            ImageKey: page.Item.ImageSourceUrl,
            ImageAlternativeText: page.Item.Name,
            Tint: pictureColour.GetHueStep(page.Item.ImageSourceUrl, gameSlug),
            Number: formatter.FormatPrice(price.Amount),
            UpdatedAt: new DateTimeOffset(DateTime.SpecifyKind(price.ObservedAtUtc, DateTimeKind.Utc)),
            Points: [.. (history?.Points ?? []).Select(point => new ChartPoint(DateOnly.FromDateTime(point.PeriodStartUtc), point.Close, point.IsCarriedForward, point.IsImported))],
            PointFormat: StageNumberFormat.Dollars,
            ActionText: text["Action." + gameSlug].Value,
            ActionUrl: ItemPageBodyBuilder.ItemPath(gameSlug, itemSlug));
    }
}
