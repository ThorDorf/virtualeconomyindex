namespace VirtualEconomyIndex.Domain.Catalogue;

/// <summary>
/// One of our own drawings of a kind of thing, such as a potion or a sword, for items whose game does not let us show its
/// pictures. It stands where the address of a picture stands, as <c>object:potion-red</c>, and is no picture of the item itself.
/// </summary>
public static class ItemDrawing
{
    public const string Prefix = "object:";

    public static string KeyOf(string drawing, string colour) => Prefix + drawing + "-" + colour;

    /// <summary>The picture a setting names: one of our drawings by its file name, or the whole address of a real picture.</summary>
    public static string FromSetting(string value) => value.StartsWith("https://", StringComparison.Ordinal) ? value : Prefix + value;

    public static bool IsDrawing(string? imageSourceUrl) => imageSourceUrl?.StartsWith(Prefix, StringComparison.Ordinal) == true;

    /// <summary>The name of the file without its ending, for example <c>potion-red</c>, or null for a real picture.</summary>
    public static string? FileNameOf(string? imageSourceUrl) => IsDrawing(imageSourceUrl) ? imageSourceUrl![Prefix.Length..] : null;

    /// <summary>The address of a picture of the item itself, or null when there is only a drawing or nothing.</summary>
    public static string? RealPicture(string? imageSourceUrl) => IsDrawing(imageSourceUrl) ? null : imageSourceUrl;
}
