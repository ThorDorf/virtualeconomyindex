namespace VirtualEconomyIndex.Data.Imaging;

/// <summary>Turns an SVG document into a picture (architecture section 3.9).</summary>
public interface ISvgRasteriser
{
    Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken);

    /// <summary>The same as JPEG, a tenth of the size when the document holds pictures. It knows no transparency.</summary>
    Task<byte[]> RenderJpegAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken);
}
