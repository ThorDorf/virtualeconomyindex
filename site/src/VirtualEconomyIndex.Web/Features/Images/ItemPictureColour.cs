using System.Globalization;
using System.Security.Cryptography;
using System.Text;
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

    private readonly Dictionary<string, int> steps = Read();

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

        var hash = GetHash(imageSourceUrl);
        return steps.TryGetValue(GetLineKey(hash), out var step) ? step : hash[^1] % ItemTintColour.HueCount;
    }

    public bool HasClearColour(string? imageSourceUrl) =>
        !string.IsNullOrEmpty(imageSourceUrl) && steps.ContainsKey(GetLineKey(GetHash(imageSourceUrl)));

    /// <summary>The hash of the picture key, which is the same on every image host, or of the whole address where there is no key.</summary>
    private static byte[] GetHash(string imageSourceUrl) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(ItemImageUrlProvider.GetKey(imageSourceUrl) ?? imageSourceUrl));

    private static string GetLineKey(byte[] hash) => Convert.ToHexStringLower(hash)[..KeyLength];

    public int? GetHueStep(string? imageSourceUrl, string gameSlug) =>
        string.IsNullOrWhiteSpace(imageSourceUrl) && options.Value.GameTints.TryGetValue(gameSlug, out var step)
            ? step
            : GetHueStep(imageSourceUrl);

    private static Dictionary<string, int> Read()
    {
        using var stream = typeof(ItemPictureColour).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"The embedded file {ResourceName} is missing.");
        using var reader = new StreamReader(stream);
        var steps = new Dictionary<string, int>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            steps.Add(line[..KeyLength], int.Parse(line.AsSpan(KeyLength + 1), CultureInfo.InvariantCulture));
        }

        return steps;
    }
}
