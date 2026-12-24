namespace VirtualEconomyIndex.Web.Components.Stage;

/// <summary>The data the stage view prints.</summary>
public sealed record StageViewModel(
    StageContent Content,
    string HeadingTag,
    string CssClass,
    string? HeadingClass,
    string Tint,
    string? ChangeText,
    string? ChangeIcon);
