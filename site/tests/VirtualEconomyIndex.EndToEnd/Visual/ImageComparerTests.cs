using SkiaSharp;

namespace VirtualEconomyIndex.EndToEnd.Visual;

/// <summary>Self-tests of <see cref="ImageComparer"/>. Untagged: they need no browser and run with the unit tests.</summary>
public sealed class ImageComparerTests
{
    private static readonly SKColor Background = new(30, 40, 50);
    private static readonly SKColor Changed = new(220, 200, 10);

    [Fact]
    public void Identical_images_match()
    {
        var image = CreatePng(100, 100);

        var result = ImageComparer.Compare(image, CreatePng(100, 100));

        Assert.True(result.Matches, result.Description);
        Assert.Equal(0, result.DifferentPixelCount);
    }

    [Fact]
    public void One_changed_pixel_in_a_100_by_100_image_matches()
    {
        var result = ImageComparer.Compare(CreatePng(100, 100), CreatePng(100, 100, changedBlockSize: 1));

        Assert.True(result.Matches, result.Description);
        Assert.Equal(1, result.DifferentPixelCount);
    }

    [Fact]
    public void A_changed_10_by_10_block_fails()
    {
        var result = ImageComparer.Compare(CreatePng(100, 100), CreatePng(100, 100, changedBlockSize: 10));

        Assert.False(result.Matches);
        Assert.Equal(100, result.DifferentPixelCount);
        Assert.NotEmpty(result.DifferenceImage);
    }

    [Fact]
    public void Different_sizes_fail()
    {
        var result = ImageComparer.Compare(CreatePng(100, 100), CreatePng(100, 101));

        Assert.False(result.Matches);
        Assert.True(result.SizesDiffer);
    }

    [Fact]
    public void A_change_within_three_percent_per_channel_matches()
    {
        var nearlyBackground = new SKColor((byte)(Background.Red + 7), Background.Green, Background.Blue);

        var result = ImageComparer.Compare(CreatePng(100, 100), CreatePng(100, 100, changedBlockSize: 100, changedColour: nearlyBackground));

        Assert.True(result.Matches, result.Description);
        Assert.Equal(0, result.DifferentPixelCount);
    }

    private static byte[] CreatePng(int width, int height, int changedBlockSize = 0, SKColor? changedColour = null)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        bitmap.Erase(Background);
        for (var row = 0; row < changedBlockSize; row++)
        {
            for (var column = 0; column < changedBlockSize; column++)
            {
                bitmap.SetPixel(column, row, changedColour ?? Changed);
            }
        }

        using var image = SKImage.FromBitmap(bitmap);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
