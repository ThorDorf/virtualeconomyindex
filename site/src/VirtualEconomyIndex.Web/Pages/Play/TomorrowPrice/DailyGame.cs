namespace VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;

/// <summary>
/// A game with a new round every day that counts for the days in a row. Each game registers its own as a singleton, and puts
/// its <see cref="Key"/> and the values of <see cref="DailyRound"/> on its result.
/// </summary>
/// <param name="Key">What the browser keeps for a played round, such as <c>this-or-that</c>.</param>
/// <param name="Path">Its address.</param>
/// <param name="Name">Its name as links print it.</param>
/// <param name="Order">The game with the lowest number that was not played today is offered next.</param>
public sealed record DailyGame(string Key, string Path, string Name, int Order);
