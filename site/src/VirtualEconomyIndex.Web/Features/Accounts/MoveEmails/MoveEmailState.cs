namespace VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

/// <summary>What the watchlist page says about the emails.</summary>
/// <param name="IsOn">True when the account gets them.</param>
/// <param name="Address">Where they go, or null without a sign-in.</param>
/// <param name="SmallestMoveText">The move an item needs, such as "10%".</param>
public sealed record MoveEmailState(bool IsOn, string? Address, string SmallestMoveText);
