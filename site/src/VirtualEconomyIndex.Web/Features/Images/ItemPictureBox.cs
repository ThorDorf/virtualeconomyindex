namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>Where the object stands in its picture, in whole percent of the 4 to 3 box.</summary>
public readonly record struct ItemPictureBox(int Left, int Top, int Right, int Bottom)
{
    /// <summary>The whole picture, for one whose edges are not known.</summary>
    public static readonly ItemPictureBox Whole = new(0, 0, 100, 100);

    /// <summary>The part of a picture of <paramref name="width"/> pixels that holds the object, as the <c>viewBox</c> of an SVG.</summary>
    public string ToViewBox(int width)
    {
        var height = width * 3 / 4;
        return FormattableString.Invariant(
            $"{Left * width / 100m:0.##} {Top * height / 100m:0.##} {(Right - Left) * width / 100m:0.##} {(Bottom - Top) * height / 100m:0.##}");
    }
}
