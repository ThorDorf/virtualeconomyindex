namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>A tool that stands on another page than its own.</summary>
public sealed class LinkedToolOptions
{
    /// <summary>The name of its texts: <c>Linked:{Key}:Title</c> and <c>Linked:{Key}:Summary</c> of <see cref="ToolShared"/>.</summary>
    public string Key { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    /// <summary>The address of the picture on its card.</summary>
    public string? ImageKey { get; set; }

    /// <summary>The colour of its card: hue step 0 to 11.</summary>
    public int? Tint { get; set; }
}
