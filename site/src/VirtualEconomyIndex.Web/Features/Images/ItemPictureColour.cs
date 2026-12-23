using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ItemTint;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Pages.Items.Item;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>
/// Singleton implementation of <see cref="IItemPictureColour"/>. Reads the embedded file <c>item-picture-colours.txt</c>
/// once; <c>infrastructure/item_picture_colours.py</c> writes that file and describes its lines.
/// </summary>
public sealed class ItemPictureColour(IOptions<ItemPageOptions> options) : IItemPictureColour
{
    private const string ResourceName = "VirtualEconomyIndex.Web.Features.Images.item-picture-colours.txt";
    private const int KeyLength = 12;

    /// <summary>Ends the line of a framed picture.</summary>
    private const char FrameMark = 'f';

    /// <summary>The hue of the ground below one of our own drawings, by the colour in its name; the others stand on a neutral ground.</summary>
    private static readonly Dictionary<string, int> DrawingHues = new(StringComparer.Ordinal)
    {
        ["red"] = 1,
        ["orange"] = 2,
        ["gold"] = 3,
        ["yellow"] = 3,
        ["green"] = 5,
        ["teal"] = 6,
        ["blue"] = 9,
        ["violet"] = 10,
    };

    private readonly Dictionary<string, (int? Step, bool IsFramed)> pictures = Read();

    public int? GetHueStep(string? imageSourceUrl)
    {
        if (string.IsNullOrEmpty(imageSourceUrl))
        {
            return null;
        }

        if (ItemImageUrlProvider.IsDrawn(imageSourceUrl))
        {
            return options.Value.PictureTints.TryGetValue(imageSourceUrl, out var drawnStep) ? drawnStep : null;
        }

        if (ItemDrawing.IsDrawing(imageSourceUrl))
        {
            return GetDrawingHue(imageSourceUrl!);
        }

        var hash = GetHash(imageSourceUrl);
        return pictures.GetValueOrDefault(GetLineKey(hash)).Step ?? hash[^1] % ItemTintColour.HueCount;
    }

    public bool HasClearColour(string? imageSourceUrl) => ItemDrawing.IsDrawing(imageSourceUrl)
        ? GetDrawingHue(imageSourceUrl!) is not null
        : !string.IsNullOrEmpty(imageSourceUrl) && pictures.GetValueOrDefault(GetLineKey(GetHash(imageSourceUrl))).Step is not null;

    public bool IsFramed(string? imageSourceUrl) =>
        !string.IsNullOrEmpty(imageSourceUrl) && pictures.GetValueOrDefault(GetLineKey(GetHash(imageSourceUrl))).IsFramed;

    private static int? GetDrawingHue(string imageSourceUrl) =>
        DrawingHues.TryGetValue(imageSourceUrl[(imageSourceUrl.LastIndexOf('-') + 1)..], out var hue) ? hue : null;

    /// <summary>The hash of the picture key, which is the same on every image host, or of the whole address where there is no key.</summary>
    private static byte[] GetHash(string imageSourceUrl) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(ItemImageUrlProvider.GetKey(imageSourceUrl) ?? imageSourceUrl));

    /// <summary>The first word of the line of a picture, in this file and in <c>item-picture-edges.txt</c>.</summary>
    internal static string GetLineKey(string imageSourceUrl) => GetLineKey(GetHash(imageSourceUrl));

    private static string GetLineKey(byte[] hash) => Convert.ToHexStringLower(hash)[..KeyLength];

    public int? GetHueStep(string? imageSourceUrl, string gameSlug) =>
        string.IsNullOrWhiteSpace(imageSourceUrl) && options.Value.GameTints.TryGetValue(gameSlug, out var step)
            ? step
            : GetHueStep(imageSourceUrl);

    private static Dictionary<string, (int? Step, bool IsFramed)> Read()
    {
        using var stream = typeof(ItemPictureColour).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded file {ResourceName} is missing.");
        using var reader = new StreamReader(stream);
        var pictures = new Dictionary<string, (int? Step, bool IsFramed)>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            var step = line.AsSpan(KeyLength + 1).TrimEnd(FrameMark);
            pictures.Add(line[..KeyLength], (step.IsEmpty ? null : int.Parse(step, CultureInfo.InvariantCulture), line[^1] == FrameMark));
        }

        return pictures;
    }
}
