namespace VirtualEconomyIndex.Data.Imaging;

/// <summary>
/// A picture drawn over an SVG document, without its empty edges, as large as fits in the middle of a box and with a soft shadow.
/// It is not part of the document, because there it would be text many times its size, and the server has little memory.
/// </summary>
/// <param name="File">The file as its source gave it.</param>
/// <param name="Left">The left edge of the box.</param>
/// <param name="Top">Its upper edge.</param>
/// <param name="Width">Its width.</param>
/// <param name="Height">Its height.</param>
/// <param name="IsPixelArt">Whether it is enlarged by whole steps, so that it stays sharp.</param>
public sealed record RasterPicture(byte[] File, double Left, double Top, double Width, double Height, bool IsPixelArt);
