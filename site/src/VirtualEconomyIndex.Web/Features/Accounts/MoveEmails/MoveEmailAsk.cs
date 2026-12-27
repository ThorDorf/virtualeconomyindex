using VirtualEconomyIndex.Data.AccountServices.AlertItems;

namespace VirtualEconomyIndex.Web.Features.Accounts.MoveEmails;

/// <summary>What a sign-in link with a <see cref="MoveEmailRequest"/> says about it.</summary>
/// <param name="FirstItem">The item it shows.</param>
/// <param name="Names">The items in words, such as "Twisted bow and 3 more".</param>
/// <param name="Condition">What the emails wait for, such as "Moves 10% in a day".</param>
public sealed record MoveEmailAsk(AlertItem FirstItem, string Names, string Condition);
