using VirtualEconomyIndex.Notifications.Delivery;
using VirtualEconomyIndex.Web.Features.Images;

namespace VirtualEconomyIndex.Web.Features.Accounts;

/// <summary>The colours of the stages of the site by hue step, as mail programs understand them.</summary>
public sealed class EmailGround(IItemPictureColour pictureColour) : IEmailGround
{
    private const string PhotographGround = "#2c2c2e";

    private static readonly string[] Grounds =
        ["#ffcedc", "#ffd0c7", "#fdd5b7", "#edddb1", "#d8e5b8", "#c3eac9", "#b3ecdf", "#b0eaf4", "#bbe4ff", "#ceddff", "#e4d6ff", "#f6d0f1"];

    public string ColourOf(string? imageSourceUrl) => pictureColour.IsFramed(imageSourceUrl)
        ? PhotographGround
        : ColourOf(pictureColour.GetHueStep(imageSourceUrl));

    public string ColourOf(string? imageSourceUrl, string gameSlug) => pictureColour.IsFramed(imageSourceUrl)
        ? PhotographGround
        : ColourOf(pictureColour.GetHueStep(imageSourceUrl, gameSlug));

    private static string ColourOf(int? step) => step is { } known ? Grounds[known % Grounds.Length] : EmailLayout.NeutralGround;
}
