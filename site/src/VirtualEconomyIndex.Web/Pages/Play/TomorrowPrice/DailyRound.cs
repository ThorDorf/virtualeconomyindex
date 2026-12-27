namespace VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;

/// <summary>A finished round that counts for a day, as <c>daily-game.js</c> reads it from the page.</summary>
/// <param name="Game">The <see cref="DailyGame.Key"/> of the game.</param>
/// <param name="Day">The day the round belongs to.</param>
/// <param name="NextRoundAtUtc">When the next rounds and the answer to <paramref name="Question"/> are there.</param>
/// <param name="Question">The question about tomorrow; null for the round of yesterday, or when no item fits.</param>
public sealed record DailyRound(string Game, DateOnly Day, DateTime NextRoundAtUtc, TomorrowPriceQuestion? Question);
