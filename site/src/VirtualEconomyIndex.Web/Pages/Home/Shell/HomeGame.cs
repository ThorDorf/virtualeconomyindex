namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>A game with the picture that stands for it; one with a background of its own fills its tile.</summary>
public sealed record HomeGame(string Name, string Path, string? ImageKey, string Tint, bool FillsTile);
