namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>The background colour that fits an item picture. Reads from memory, so it can be called for every tile.</summary>
public interface IItemPictureColour
{
    /// <summary>
    /// The hue step 0 to 11 of the picture: step k is the OKLCH hue 30 times k degrees. A picture without a clear colour of
    /// its own (<see cref="HasClearColour"/>) gets a step that follows from its address, so it is the same on every page.
    /// <c>null</c> means that there is no picture, or that it is one of our own without a colour (<see cref="Pages.Items.Item.ItemPageOptions.PictureTints"/>).
    /// </summary>
    int? GetHueStep(string? imageSourceUrl);

    /// <summary>
    /// Whether the picture was measured and has one colour that stands out; false for a grey, black, white or many-coloured
    /// picture, or one that was not measured yet.
    /// </summary>
    bool HasClearColour(string? imageSourceUrl);

    /// <summary>Whether the picture is a photograph with its own background, as in Dota 2, which should fill its tile instead of standing on it.</summary>
    bool IsFramed(string? imageSourceUrl);

    /// <summary>The same as <see cref="GetHueStep(string?)"/>, but an item without a picture gets the colour of its game (<see cref="Pages.Items.Item.ItemPageOptions.GameTints"/>).</summary>
    int? GetHueStep(string? imageSourceUrl, string gameSlug);
}
