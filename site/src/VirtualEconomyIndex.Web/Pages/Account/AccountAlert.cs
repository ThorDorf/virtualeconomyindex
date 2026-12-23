using VirtualEconomyIndex.Web.Features.Accounts.Scene;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>One alert on the account home.</summary>
/// <param name="Identifier">Its number.</param>
/// <param name="Path">Where it is changed.</param>
/// <param name="Scene">The item with its line; null when its page is gone.</param>
/// <param name="Condition">What it waits for, such as "Falls to $25.00".</param>
/// <param name="State">How far it is: "10% to go", "Reached 23 Dec", "Paused".</param>
/// <param name="IsWatching">False when it does nothing until its owner turns it on.</param>
/// <param name="IsAboutLowestAsk">True when it watches the cheapest offer instead of the typical price.</param>
public sealed record AccountAlert(long Identifier, string Path, AccountScene? Scene, string Condition, string? State, bool IsWatching, bool IsAboutLowestAsk);
