using VirtualEconomyIndex.Web.Features.Accounts.Scene;

namespace VirtualEconomyIndex.Web.Pages.Account;

/// <summary>What the account home opens with: an alert that was just saved, or the biggest move among the items of the account.</summary>
/// <param name="Scene">The item.</param>
/// <param name="Heading">Such as "Up 4.2%".</param>
/// <param name="Lead">Such as "Since you were here on Tuesday".</param>
/// <param name="IsSaved">True for the alert that was just saved.</param>
public sealed record AccountNews(AccountScene Scene, string Heading, string Lead, bool IsSaved);
