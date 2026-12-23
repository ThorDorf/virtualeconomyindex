using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.SparklineRendering;

namespace VirtualEconomyIndex.Web.Components.ItemGraphTile;

/// <summary>One item standing on its own price graph, on a background in its own colour. The whole tile is one link.</summary>
public sealed class ItemGraphTileViewComponent : ViewComponent
{
    private const int GraphWidth = 300;
    private const int GraphHeight = 100;

    /// <summary>A price of more characters is shortened.</summary>
    private const int LongPriceLength = 11;

    /// <summary>The ground below the line, so that the price printed on it never meets the line.</summary>
    private const int GroundHeight = 90;

    /// <summary>The empty edge the renderer leaves around the line; cut off so that the line reaches both sides of the tile.</summary>
    private const int RendererPadding = 2;

    private static readonly string GraphViewBox = string.Create(
        CultureInfo.InvariantCulture,
        $"{RendererPadding} 0 {GraphWidth - 2 * RendererPadding} {GraphHeight + GroundHeight}");

    private readonly IDisplayFormatter formatter;

    public ItemGraphTileViewComponent(IDisplayFormatter formatter)
    {
        this.formatter = formatter ?? throw new ArgumentNullException(nameof(formatter));
    }

    public IViewComponentResult Invoke(ItemGraphTileContent content)
    {
        ArgumentNullException.ThrowIfNull(content);

        var graph = SparklineRenderer.Render(content.DailyCloses ?? [], GraphWidth, GraphHeight);
        var ground = graph.IsEmpty
            ? null
            : string.Create(
                CultureInfo.InvariantCulture,
                $"{graph.PolylinePoints} {GraphWidth - RendererPadding},{GraphHeight + GroundHeight} {RendererPadding},{GraphHeight + GroundHeight}");

        var valueText = content.ValueText ?? (content.Price is { } price ? FormatPrice(price) : null);
        var model = new ItemGraphTileViewModel(
            content.Name,
            content.Url,
            string.IsNullOrWhiteSpace(content.ImageKey) ? null : content.ImageKey,
            ItemTintColour.AttributeValue(content.TintHue),
            valueText,
            valueText is null || content.ChangePercent is null ? null : ChangeText(content.ChangePercent.Value),
            graph.IsEmpty ? null : graph.PolylinePoints,
            ground,
            GraphViewBox,
            content.Caption);

        // The explicit path: the Razor Pages view search does not look in Components/ by itself.
        return View("/Components/ItemGraphTile/Default.cshtml", model);
    }

    /// <summary>A price of many digits, such as "149,999,997 gp", is easier to grasp as "150.0M gp", and that fits a narrow tile.</summary>
    private string FormatPrice(decimal price) =>
        formatter.FormatPrice(price) is { Length: <= LongPriceLength } text ? text : formatter.FormatCompactPrice(price);

    /// <summary>Ink with an arrow: green and red text are not readable on every item colour.</summary>
    private string ChangeText(decimal changePercent)
    {
        var text = formatter.FormatChangePercent(changePercent);
        return formatter.GetChangeDirection(changePercent) switch
        {
            ChangeDirection.Gain => "▲ " + text,
            ChangeDirection.Loss => "▼ " + text,
            _ => text,
        };
    }
}
