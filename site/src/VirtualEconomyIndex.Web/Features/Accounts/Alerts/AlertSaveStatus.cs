namespace VirtualEconomyIndex.Web.Features.Accounts.Alerts;

/// <summary>What came of saving an alert.</summary>
public enum AlertSaveStatus
{
    Saved,

    /// <summary>The item does not exist, or its game is not public.</summary>
    ItemNotFound,

    /// <summary>No condition was chosen.</summary>
    ConditionInvalid,

    ThresholdInvalid,

    /// <summary>The price is already there, so the alert would fire at once.</summary>
    AlreadyReached,

    LimitReached,

    /// <summary>The alert is not there, or it belongs to somebody else.</summary>
    AlertNotFound,

    /// <summary>The account was deleted while its session was still open.</summary>
    AccountNotFound,
}
