namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>One item whose price the visitor guesses: its page, its true price and the prices to choose from, the lowest first.</summary>
public sealed record HomeGuessRound(string ItemName, string GameName, string Path, string ImageKey, string Tint, string PriceText, IReadOnlyList<HomeGuess> Guesses);
