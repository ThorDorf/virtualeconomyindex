using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>One alert of the signed-in user with its item. The item is null when its page is gone.</summary>
public sealed record AlertListEntry(Alert Alert, AlertItem? Item);
