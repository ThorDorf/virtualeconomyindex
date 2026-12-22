namespace VirtualEconomyIndex.Web.Components.ConsentBannerContainer;

/// <summary>The settings and texts of the cookie choice.</summary>
public sealed record ConsentBannerContainerViewModel(
    int Version,
    int MaximumAgeDays,
    string Heading,
    string Text,
    string PolicyLinkText,
    string DeclineLabel,
    string AcceptLabel);
