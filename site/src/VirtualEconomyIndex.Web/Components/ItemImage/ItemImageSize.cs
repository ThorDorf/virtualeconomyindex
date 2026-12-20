namespace VirtualEconomyIndex.Web.Components.ItemImage;

/// <summary>The widths item images are printed at (design document section 4.4); the height is three quarters of the width.</summary>
public static class ItemImageSize
{
    /// <summary>The allowed widths in pixels.</summary>
    public static readonly IReadOnlyList<int> Allowed = [64, 128, 256, 512];

    /// <summary>The height in pixels for a width, at the aspect ratio 4 to 3.</summary>
    public static int HeightFor(int width) => width * 3 / 4;
}
