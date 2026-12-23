namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>
/// One navigation link. The label is the resource <paramref name="LabelResourceKey"/> of <paramref name="ResourceType"/>;
/// entries are sorted by <paramref name="Order"/> then <paramref name="Path"/>.
/// </summary>
public sealed record NavigationEntry(NavigationArea Area, string LabelResourceKey, Type ResourceType, string Path, int Order, string? ParentPath)
{
    /// <summary>
    /// For an entry of <see cref="NavigationArea.Game"/>: the path of the <see cref="NavigationArea.Header"/> entry it stands in for
    /// while a page of its game is open. The word in the bar stays the same and leads to the page of the game.
    /// </summary>
    public string? InPlaceOf { get; init; }

    /// <summary>For an entry of <see cref="NavigationArea.Header"/>: its icon in the bar at the foot of a phone. An entry without one is not in it.</summary>
    public string? Icon { get; init; }
}
