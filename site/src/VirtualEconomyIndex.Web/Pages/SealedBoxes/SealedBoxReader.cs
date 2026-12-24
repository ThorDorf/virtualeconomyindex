using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.SealedBoxes;

/// <summary>Reads the set, the version and the shop price of a sealed product from its name and the configuration.</summary>
public sealed partial class SealedBoxReader(IOptions<SealedBoxOptions> options)
{
    /// <summary>The name the source writes without its accent, and how the shop with that name distinguishes its version.</summary>
    private const string PlainName = "Pokemon";

    private const string AccentedName = "Pokémon";

    /// <summary>The box, or null when its kind has no list.</summary>
    public SealedBox? Read(string gameSlug, string categorySlug, string productName, SealedTradingCardProduct product)
    {
        ArgumentNullException.ThrowIfNull(productName);
        ArgumentNullException.ThrowIfNull(product);
        if (!options.Value.Games.TryGetValue(gameSlug, out var kinds) || !kinds.TryGetValue(categorySlug, out var kind))
        {
            return null;
        }

        var match = Regex.Match(productName, kind.ProductPattern, RegexOptions.CultureInvariant);
        var isOther = product.SetName is null || !match.Success
            || (kind.OtherPattern is { Length: > 0 } pattern && Regex.IsMatch(productName, pattern, RegexOptions.CultureInvariant));
        var shopPrice = isOther ? null : ShopPriceOf(kind, product.SetName!, productName);
        if (!match.Success)
        {
            return new SealedBox(WithAccent(productName), string.Empty, isOther, null, null);
        }

        // "Paradox Rift Pokemon Center Elite Trainer Box (Exclusive) [Roaring Moon]": the set, the product, its version.
        var setName = productName[..match.Index].Trim();
        var version = match.Groups["version"].Captures.Select(capture => capture.Value.Trim());
        var details = Detail().Matches(productName[(match.Index + match.Length)..])
            .Select(detail => detail.Groups[1].Value)
            .Where(detail => detail != "Exclusive");
        return new SealedBox(
            WithAccent(setName.Length > 0 ? setName : product.SetName ?? productName),
            WithAccent(string.Join(", ", [.. version, .. details])),
            isOther,
            shopPrice?.Price,
            shopPrice?.Source);
    }

    /// <summary>The price of the version the name tells; a version without a price of its own never gets that of the usual box.</summary>
    private static ShopPriceOptions? ShopPriceOf(SealedBoxKindOptions kind, string setName, string productName)
    {
        var version = kind.Versions.FirstOrDefault(name => productName.Contains(name, StringComparison.Ordinal)) ?? string.Empty;
        return kind.ShopPrices.FirstOrDefault(price => price.Set == setName && price.Version == version);
    }

    private static string WithAccent(string text) => text.Replace(PlainName, AccentedName, StringComparison.Ordinal);

    [GeneratedRegex(@"[\[(]([^\])]+)[\])]")]
    private static partial Regex Detail();
}
