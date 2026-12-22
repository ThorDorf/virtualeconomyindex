namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>The background colour that fits an item picture. Reads from memory, so it can be called for every tile.</summary>
public interface IItemPictureColour
{
    /// <summary>
    /// The hue step 0 to 11 of the picture: step k is the OKLCH hue 30 times k degrees. <c>null</c> means neutral: a grey,
    /// black, white or many-coloured picture, or one that was not measured yet.
    /// </summary>
    int? GetHueStep(string? imageSourceUrl);

    /// <summary>The same, but an item without a picture gets the colour of its game (<see cref="ItemImageOptions.HueStepsOfGamesWithoutPictures"/>).</summary>
    int? GetHueStep(string? imageSourceUrl, string gameSlug);
}
