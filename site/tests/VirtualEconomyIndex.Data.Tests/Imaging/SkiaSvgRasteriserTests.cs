using Microsoft.Extensions.Options;
using SkiaSharp;
using VirtualEconomyIndex.Data.Imaging;

namespace VirtualEconomyIndex.Data.Tests.Imaging;

public sealed class SkiaSvgRasteriserTests : IDisposable
{
    private readonly SkiaSvgRasteriser rasteriser = new(Options.Create(new ShareCardOptions()));

    public void Dispose() => rasteriser.Dispose();

    [Theory]
    [InlineData(1200, 630)]
    [InlineData(1200, 675)]
    public async Task A_picture_has_the_size_that_was_asked_for(int width, int height)
    {
        var png = await rasteriser.RenderPngAsync(Svg(width, height, "<rect width=\"100%\" height=\"100%\" fill=\"#102030\"/>"), width, height, CancellationToken.None);

        using var bitmap = SKBitmap.Decode(png);
        Assert.Equal((width, height), (bitmap.Width, bitmap.Height));
        Assert.Equal(new SKColor(0x10, 0x20, 0x30), bitmap.GetPixel(width / 2, height / 2));
    }

    [Fact]
    public async Task Text_is_drawn_in_both_weights_of_the_embedded_font()
    {
        var medium = await InkAsync(500);
        var semiBold = await InkAsync(600);

        Assert.True(medium > 0, "The text left no pixel.");
        Assert.True(semiBold > medium, "The heavier weight is not heavier.");
    }

    [Theory]
    [InlineData("<svg")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><rect></svg>")]
    public async Task A_document_that_is_not_valid_is_refused(string document) =>
        await Assert.ThrowsAsync<FormatException>(() => rasteriser.RenderPngAsync(document, 100, 100, CancellationToken.None));

    private async Task<int> InkAsync(int weight)
    {
        var text = $"<text x=\"10\" y=\"80\" font-family=\"Inter\" font-size=\"60\" font-weight=\"{weight}\" fill=\"#ffffff\">$31.65</text>";
        using var bitmap = SKBitmap.Decode(await rasteriser.RenderPngAsync(Svg(300, 100, text), 300, 100, CancellationToken.None));
        return bitmap.Pixels.Sum(pixel => pixel.Alpha);
    }

    private static string Svg(int width, int height, string content) =>
        $"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{width}\" height=\"{height}\" viewBox=\"0 0 {width} {height}\">{content}</svg>";
}
