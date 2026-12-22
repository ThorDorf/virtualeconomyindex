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

    /// <summary>The background colour of the games whose items have no picture: the game slug and a hue step 0 to 11.</summary>
    public Dictionary<string, int> HueStepsOfGamesWithoutPictures { get; } = new(StringComparer.Ordinal);
}
