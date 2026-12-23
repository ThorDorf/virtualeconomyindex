namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>A released game that has a round, with the address of that round.</summary>
/// <param name="GameSlug">The slug of the game, such as <c>osrs</c>.</param>
/// <param name="Name">The full name of the game.</param>
/// <param name="Path">The address of its round.</param>
/// <param name="RoundStartDate">The day its newest round started.</param>
public sealed record HigherOrLowerPlayableGame(string GameSlug, string Name, string Path, DateOnly RoundStartDate);
