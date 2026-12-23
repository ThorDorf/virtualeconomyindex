namespace VirtualEconomyIndex.Web.Components.Navigation;

/// <summary>
/// One navigation link. The label is the resource <paramref name="LabelResourceKey"/> of <paramref name="ResourceType"/>;
/// entries are sorted by <paramref name="Order"/> then <paramref name="Path"/>.
/// </summary>
public sealed record NavigationEntry(NavigationArea Area, string LabelResourceKey, Type ResourceType, string Path, int Order, string? ParentPath)
{
    /// <summary>True when the link belongs in the menus of its own game only, because every game has the same one.</summary>
    public bool IsOnlyInItsGame { get; init; }
}
