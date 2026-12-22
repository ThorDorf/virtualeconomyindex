using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ItemShowroom;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Pages.ItemPriceLists.List;

/// <summary>Builds the showroom of a game: one stage per famous item, with its price, its line and what that price buys.</summary>
public sealed class ItemPriceListShowroomBuilder(
    ItemPriceListReader reader,
    IItemPictureColour pictureColour,
    IStringLocalizer<ItemPriceListModel> text,
    IOptions<ItemPriceListOptions> options)
{
    private const int MinimumStages = 2;

    /// <summary>The showroom, or null for a game without one or while fewer than two of its items have a page and a line.</summary>
    /// <param name="gameSlug">The game.</param>
    /// <param name="page">What the stages share with the page they open: its heading as <see cref="StageContent.Kind"/>, its breadcrumb and its choices.</param>
    /// <param name="cancellationToken">Stops the reading.</param>
    public async Task<ItemShowroomContent?> BuildAsync(string gameSlug, StageContent page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(page);

        if (await reader.ReadShowroomAsync(gameSlug, cancellationToken) is not { } prices)
        {
            return null;
        }

        var showroom = options.Value.Games[gameSlug].Showroom!;
        var rows = prices.Rows.ToDictionary(row => row.Name, StringComparer.OrdinalIgnoreCase);
        var comparison = rows.GetValueOrDefault(showroom.ComparisonItemName);
        var stages = showroom.ItemNames
            .Select(name => rows.GetValueOrDefault(name))
            .OfType<ItemPriceListRowReadModel>()
            .Where(row => row.UrlPath is not null && row.Closes.Count >= SvgChartRenderer.MinimumPoints)
            .Select(row => page with
            {
                Name = row.Name,
                Lead = comparison is null ? null : Compare(gameSlug, row, comparison, showroom.ComparisonItemsPerYear),
                ImageKey = row.ImageSourceUrl,
                Tint = pictureColour.GetHueStep(row.ImageSourceUrl, gameSlug),
                Number = row.Price.ToString("N0", CultureInfo.InvariantCulture),
                Unit = text["UnitGold"].Value,
                ChangePercent = row.ChangeWindowPercent,
                ChangeWindow = text.OfGame(gameSlug, "StageChangeWindow").Value,
                Note = text["ShowroomNote"].Value,
                Points = [.. row.Closes.Select(close => new ChartPoint(close.Date, close.Price))],
                PointFormat = new StageNumberFormat(),
                ActionText = text["StageItemLink", row.Name].Value,
                ActionUrl = row.UrlPath,
            })
            .ToList();
        return stages.Count < MinimumStages ? null : new ItemShowroomContent(text.OfGame(gameSlug, "ShowroomLabel").Value, stages);
    }

    /// <summary>What the price buys, such as "One blue partyhat buys 584 bonds. That is 29 years of membership."</summary>
    private string? Compare(string gameSlug, ItemPriceListRowReadModel row, ItemPriceListRowReadModel comparison, int comparisonItemsPerYear)
    {
        var count = Math.Floor(row.Price / comparison.Price);
        var years = Math.Floor(count / comparisonItemsPerYear);
        return count < 2m
            ? null
            : text.OfGame(
                gameSlug,
                years < 2m ? "ShowroomComparison" : "ShowroomComparisonYears",
                char.ToLowerInvariant(row.Name[0]) + row.Name[1..],
                count.ToString("N0", CultureInfo.InvariantCulture),
                years.ToString("N0", CultureInfo.InvariantCulture)).Value;
    }
}
