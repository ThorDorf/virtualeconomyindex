#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Data.Queries.Pricing;

namespace VirtualEconomyIndex.Data.Writers;

/// <summary>One of the two items of a question.</summary>
/// <param name="Item">The item with its price on the day the round was drawn.</param>
/// <param name="GameSlug">The slug of its game.</param>
/// <param name="GameName">The name of its game.</param>
/// <param name="SaleCount">How often it was sold.</param>
/// <param name="VoteCount">How often visitors chose it.</param>
public sealed record ThisOrThatSide(HigherOrLowerItemReadModel Item, string GameSlug, string GameName, int SaleCount, int VoteCount);

/// <summary>One question of a stored round.</summary>
/// <param name="First">The item on the left or on top.</param>
/// <param name="Second">The other item.</param>
/// <param name="SalesUntil">The last day whose sales are counted.</param>
public sealed record ThisOrThatQuestion(ThisOrThatSide First, ThisOrThatSide Second, DateOnly SalesUntil);
