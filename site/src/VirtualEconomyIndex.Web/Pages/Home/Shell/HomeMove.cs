namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>A large move of one game over the window that its list has.</summary>
public sealed record HomeMove(string ItemName, string GameName, string ImageKey, decimal ChangePercent, string WindowKey);
