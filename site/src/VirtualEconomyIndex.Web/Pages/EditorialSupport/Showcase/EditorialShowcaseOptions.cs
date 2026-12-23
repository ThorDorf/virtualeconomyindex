namespace VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

/// <summary>The <c>EditorialShowcase</c> configuration section.</summary>
public sealed class EditorialShowcaseOptions
{
    public const string SectionName = "EditorialShowcase";

    /// <summary>
    /// The colour, 0 to 11, of a text about a game that shows no item, by the <c>game</c> of its front matter.
    /// A game without an entry keeps <see cref="EditorialShowcase.ReadingTint"/>.
    /// </summary>
    public Dictionary<string, int> GameTints { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>A line shorter than this many days shows no change beside the number.</summary>
    public int MinimumChangeDays { get; set; } = 7;

    /// <summary>The address of a picture for a text that shows no item, by the last part of the address of the text.</summary>
    public Dictionary<string, string> Pictures { get; } = new(StringComparer.Ordinal);

    /// <summary>
    /// The addresses of pictures of famous items for the texts that have none in <see cref="Pictures"/>, by the slug of the
    /// game, or <see cref="EveryGame"/>. Which one a text gets follows from its address, so it is the same on every page.
    /// </summary>
    public Dictionary<string, string[]> GamePictures { get; } = new(StringComparer.Ordinal);

    /// <summary>The key in <see cref="GamePictures"/> of a text about no game in particular.</summary>
    public const string EveryGame = "all";
}
