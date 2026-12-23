namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>The <c>PlacePictures</c> configuration section: the picture of a famous item on the card of a place that is no item itself.</summary>
public sealed class PlacePictureOptions
{
    public const string SectionName = "PlacePictures";

    /// <summary>The address of the picture by the slug of a tool or the name of a <see cref="WhereNextPlace"/>.</summary>
    public Dictionary<string, string> Places { get; } = new(StringComparer.Ordinal);

    /// <summary>The address of the picture, or null for a card without one.</summary>
    public string? Find(string place) => Places.GetValueOrDefault(place);
}
