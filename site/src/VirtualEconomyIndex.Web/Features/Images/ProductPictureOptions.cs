using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>The pictures of the cards and boxes at TCGplayer: one address for each product and size, <c>{BaseUrl}{product}_in_{size}.jpg</c>.</summary>
public sealed class ProductPictureOptions
{
    [Required(AllowEmptyStrings = false)]
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>The name of the picture size by width of the 4 to 3 box.</summary>
    public Dictionary<int, string> SizeNames { get; } = [];

    /// <summary>The width in pixels of a card in every size, by its name.</summary>
    public Dictionary<string, int> CardWidths { get; } = new(StringComparer.Ordinal);

    /// <summary>The products whose picture the source does not have, as found by asking for each on 24 December 2026. They show their name and price only.</summary>
    public HashSet<int> ProductsWithoutPicture { get; } = [];
}
