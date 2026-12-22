namespace VirtualEconomyIndex.Data.Imaging;

/// <summary>Turns an SVG document into a PNG picture (architecture section 3.9).</summary>
public interface ISvgRasteriser
{
    Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken);
}
