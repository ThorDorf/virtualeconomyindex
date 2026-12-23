using Microsoft.AspNetCore.Hosting;

namespace VirtualEconomyIndex.Worker.Distribution.PriceNews;

/// <summary>Reads the drawings that the site itself shows.</summary>
internal sealed class DrawingStore(IWebHostEnvironment environment) : IDrawingStore
{
    public async Task<string?> ReadAsync(string drawingName, CancellationToken cancellationToken)
    {
        var path = Path.Combine(environment.WebRootPath, "images", "objects", Path.GetFileName(drawingName) + "-512.webp");
        return File.Exists(path)
            ? "data:image/webp;base64," + Convert.ToBase64String(await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false))
            : null;
    }
}
