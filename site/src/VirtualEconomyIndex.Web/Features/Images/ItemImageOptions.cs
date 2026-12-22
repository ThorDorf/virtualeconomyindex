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

    /// <summary>The name of the picture size at Scryfall by width of the 4 to 3 box: "small" is 146 by 204 pixels, "normal" 488 by 680.</summary>
    public Dictionary<int, string> ScryfallSizeNames { get; } = [];
}
