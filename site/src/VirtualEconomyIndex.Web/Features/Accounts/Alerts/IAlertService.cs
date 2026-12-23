using VirtualEconomyIndex.Data.AccountServices.AlertItems;
using VirtualEconomyIndex.Domain.Accounts;

namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>The alerts of one user. Every method takes the user, and never reads or changes an alert of somebody else.</summary>
public interface IAlertService
{
    Task<AlertItem?> FindItemAsync(string? itemPath, CancellationToken cancellationToken);

    /// <summary>What saving this draft would say, apart from the limit of the account. It needs no sign-in.</summary>
    Task<AlertSaveStatus> CheckAsync(AlertDraft draft, CancellationToken cancellationToken);

    /// <summary>Saves a new alert. The same alert twice stays one alert.</summary>
    Task<AlertSaveStatus> CreateAsync(long userIdentifier, AlertDraft draft, CancellationToken cancellationToken);

    /// <summary>Changes the condition of an alert and starts watching again.</summary>
    Task<AlertSaveStatus> UpdateAsync(long userIdentifier, long alertIdentifier, AlertDraft draft, CancellationToken cancellationToken);

    /// <summary>All alerts, newest first.</summary>
    Task<IReadOnlyList<AlertListEntry>> ListAsync(long userIdentifier, CancellationToken cancellationToken);

    Task<Alert?> FindAsync(long userIdentifier, long alertIdentifier, CancellationToken cancellationToken);

    Task PauseAsync(long userIdentifier, long alertIdentifier, CancellationToken cancellationToken);

    /// <summary>Starts a paused or finished alert again.</summary>
    Task ResumeAsync(long userIdentifier, long alertIdentifier, CancellationToken cancellationToken);

    Task DeleteAsync(long userIdentifier, long alertIdentifier, CancellationToken cancellationToken);

    /// <summary>True when emails to this user failed so often that they were stopped.</summary>
    Task<bool> IsEmailStoppedAsync(long userIdentifier, CancellationToken cancellationToken);

    /// <summary>Tries the address again and starts the alerts that stopped with it.</summary>
    Task RestartEmailAsync(long userIdentifier, CancellationToken cancellationToken);
}
