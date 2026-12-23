namespace VirtualEconomyIndex.Web.Features.Images;

/// <summary>The edges of the object in an item picture, so that a page can let the object fill the space instead of its empty margin.</summary>
public interface IItemPictureEdges
{
    /// <summary>The box of the object; <see cref="ItemPictureBox.Whole"/> for a picture that was not measured.</summary>
    ItemPictureBox GetBox(string? imageSourceUrl);
}
