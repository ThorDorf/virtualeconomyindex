namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Our own drawings of kinds of things, such as a sword or a potion.</summary>
public interface IDrawingStore
{
    /// <summary>The drawing as a data address for an SVG, or null when there is none of that name, for example <c>potion-red</c>.</summary>
    Task<string?> ReadAsync(string drawingName, CancellationToken cancellationToken);
}
