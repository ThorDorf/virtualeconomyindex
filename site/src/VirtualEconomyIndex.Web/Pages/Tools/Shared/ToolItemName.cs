namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>The name of an item below its picture.</summary>
public static class ToolItemName
{
    /// <summary>The name without the star that Steam puts before every knife and pair of gloves.</summary>
    public static string Shown(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return name.TrimStart('★', ' ');
    }
}
