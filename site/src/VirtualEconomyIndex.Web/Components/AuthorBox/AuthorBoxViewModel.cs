namespace VirtualEconomyIndex.Web.Components.AuthorBox;

/// <summary>The data the author box view prints. <paramref name="PortraitUrl"/> is null when no portrait is shown.</summary>
public sealed record AuthorBoxViewModel(
    string Name,
    string Role,
    string Biography,
    string ProfileUrl,
    string? PortraitUrl,
    string AsideLabel,
    string ProfileLinkText);
