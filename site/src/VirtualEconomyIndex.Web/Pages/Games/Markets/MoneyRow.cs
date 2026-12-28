namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary>One way to gain with an item: bought here and sold there, bought and sold on one exchange, or bought where it is cheaper.</summary>
/// <param name="Name">The item.</param>
/// <param name="Detail">Its condition, or null.</param>
/// <param name="Path">Its page.</param>
/// <param name="ImageKey">Its picture, or null.</param>
/// <param name="How">What to do, in a few words.</param>
/// <param name="Gain">What it brings.</param>
/// <param name="IsProfit">False for money that is only saved.</param>
public sealed record MoneyRow(string Name, string? Detail, string Path, string? ImageKey, string How, string Gain, bool IsProfit);

/// <summary>The ways to gain in one game.</summary>
/// <param name="GameSlug">The game.</param>
/// <param name="GameName">Its name.</param>
/// <param name="Heading">What they are, such as "Buy here, sell there".</param>
/// <param name="Note">What the numbers count.</param>
/// <param name="Rows">The best first.</param>
/// <param name="AllPath">The page with all of them.</param>
public sealed record MoneyList(string GameSlug, string GameName, string Heading, string Note, IReadOnlyList<MoneyRow> Rows, string AllPath);
