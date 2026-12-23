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
}
