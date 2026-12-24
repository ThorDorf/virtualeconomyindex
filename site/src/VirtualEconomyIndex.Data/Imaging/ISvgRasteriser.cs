namespace VirtualEconomyIndex.Data.Imaging;

/// <summary>Turns an SVG document into a picture (architecture section 3.9).</summary>
public interface ISvgRasteriser
{
    Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken);

    /// <summary>The document with pictures drawn over it, in the pixels of the result.</summary>
    /// <param name="svgDocument">The document.</param>
    /// <param name="widthPixels">The width of the result.</param>
    /// <param name="heightPixels">Its height.</param>
    /// <param name="pictures">What is drawn over the document, in this order.</param>
    /// <param name="asJpeg">JPEG, about a third of the size of PNG when there are pictures.</param>
    /// <param name="cancellationToken">Stops the wait for a turn.</param>
    Task<byte[]> RenderAsync(string svgDocument, int widthPixels, int heightPixels, IReadOnlyList<RasterPicture> pictures, bool asJpeg, CancellationToken cancellationToken);
}
