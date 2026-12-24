using System.ComponentModel.DataAnnotations;

namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>The <c>Images</c> configuration section, with its defaults in <c>Configuration/Web.Images.json</c>.</summary>
public sealed class ItemImageOptions
{
    public const string SectionName = "Images";

    public ItemImageMode Mode { get; set; } = ItemImageMode.SteamHotLink;

    [Required(AllowEmptyStrings = false)]
    public string SteamBaseUrl { get; set; } = string.Empty;

    [MinLength(1)]
    public List<int> Sizes { get; set; } = [];

    [Required(AllowEmptyStrings = false)]
    public string SelfHostedBasePath { get; set; } = string.Empty;

    /// <summary>The host of the Magic: The Gathering card pictures; they are linked there unaltered.</summary>
    [Required(AllowEmptyStrings = false)]
    public string ScryfallBaseUrl { get; set; } = string.Empty;

    /// <summary>The name of the picture size at Scryfall by width of the 4 to 3 box.</summary>
    public Dictionary<int, string> ScryfallSizeNames { get; } = [];

    /// <summary>The width in pixels of each picture size at Scryfall.</summary>
    public Dictionary<string, int> ScryfallWidths { get; } = [];

    /// <summary>The ending of the files of those sizes; the catalogue stores an address that ends in <c>.jpg</c>.</summary>
    [Required]
    public string ScryfallExtension { get; set; } = string.Empty;

    /// <summary>The host of the pictures of Pokémon and Yu-Gi-Oh! products, which makes each of them in several sizes.</summary>
    [Required(AllowEmptyStrings = false)]
    public string TcgPlayerBaseUrl { get; set; } = string.Empty;

    /// <summary>How the address in the catalogue ends: that of the largest size.</summary>
    [Required(AllowEmptyStrings = false)]
    public string TcgPlayerStoredEnding { get; set; } = string.Empty;

    /// <summary>The ending of the address there by width of the 4 to 3 box.</summary>
    public Dictionary<int, string> TcgPlayerEndings { get; } = [];

    /// <summary>The width in pixels of a card in the picture with each ending.</summary>
    public Dictionary<string, int> TcgPlayerWidths { get; } = [];

    /// <summary>The products whose picture that host does not have, as found by asking for each on 24 December 2026. They show their name and price only.</summary>
    public HashSet<int> TcgPlayerProductsWithoutPicture { get; } = [];

    /// <summary>The endings of picture addresses behind which the host has only a question mark, for each item it has no picture of. They show their name and price only.</summary>
    public List<string> PictureEndingsOfUnknownItems { get; } = [];

    /// <summary>The beginnings of picture addresses that are shown as they are stored, in one file for every size. Their hosts are in <c>Security:ImageSources</c> too.</summary>
    public List<string> WholePictureBaseUrls { get; } = [];

    /// <summary>Those of them whose pictures are painted and only about 100 pixels wide: on a stage they stay small, because enlarged they blur.</summary>
    public List<string> SmallPictureBaseUrls { get; } = [];

    /// <summary>The endings of picture addresses whose host only enlarges a picture of 64 pixels: it is read in that size.</summary>
    public List<string> SmallPictureEndings { get; } = [];

    /// <summary>The endings of picture addresses that are photographs with their own background, all of them.</summary>
    public List<string> FramedPictureEndings { get; } = [];

    /// <summary>
    /// Small pixel pictures from a slow host, which <see cref="StoredPictureModule"/> fetches once and keeps: the beginning of
    /// their address, which the number of the item follows, by the folder they are served from.
    /// </summary>
    public Dictionary<string, string> StoredPictures { get; } = new(StringComparer.Ordinal);

    /// <summary>Where the fetched pictures are kept, from the content root.</summary>
    [Required(AllowEmptyStrings = false)]
    public string StoredPicturesDirectory { get; set; } = "App_Data/item-pictures";

    /// <summary>A visitor waits this long at most for a picture that is not kept yet, then gets the address of the source.</summary>
    [Range(1, 60)]
    public int StoredPictureTimeoutSeconds { get; set; } = 8;

    [Range(1, 20)]
    public int StoredPictureParallelRequests { get; set; } = 10;

    /// <summary>How many of them <see cref="StoredPictureJob"/> uses, so that visitors find some free.</summary>
    [Range(1, 20)]
    public int StoredPictureJobParallelRequests { get; set; } = 6;

    [Range(60, 31536000)]
    public int StoredPictureMaximumAgeSeconds { get; set; } = 2592000;
}
