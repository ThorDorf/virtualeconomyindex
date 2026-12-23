namespace VirtualEconomyIndex.Web.Pages.Home.Shell;

/// <summary>One price to tap in the guess of the opening; the right one is rounded like the others.</summary>
public sealed record HomeGuess(string PriceText, bool IsRight);
