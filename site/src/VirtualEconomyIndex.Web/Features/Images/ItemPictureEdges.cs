using System.Globalization;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>
/// Singleton implementation of <see cref="IItemPictureEdges"/>. Reads the embedded file <c>item-picture-edges.txt</c> once;
/// <c>infrastructure/item_picture_edges.py</c> writes that file and describes its lines.
/// </summary>
public sealed class ItemPictureEdges : IItemPictureEdges
{
    private const string ResourceName = "VirtualEconomyIndex.Web.Features.Images.item-picture-edges.txt";

    private readonly Dictionary<string, ItemPictureBox> boxes = Read();

    public ItemPictureBox GetBox(string? imageSourceUrl) =>
        !string.IsNullOrEmpty(imageSourceUrl) && boxes.TryGetValue(ItemPictureColour.GetLineKey(imageSourceUrl), out var box) ? box : ItemPictureBox.Whole;

    private static Dictionary<string, ItemPictureBox> Read()
    {
        using var stream = typeof(ItemPictureEdges).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded file {ResourceName} is missing.");
        using var reader = new StreamReader(stream);
        var boxes = new Dictionary<string, ItemPictureBox>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            var parts = line.Split(' ');
            boxes.Add(parts[0], new ItemPictureBox(ReadPercent(parts[1]), ReadPercent(parts[2]), ReadPercent(parts[3]), ReadPercent(parts[4])));
        }

        return boxes;
    }

    private static int ReadPercent(string text) => int.Parse(text, CultureInfo.InvariantCulture);
}
