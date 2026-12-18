namespace VirtualEconomyIndex.Web.Seo.IndexNow;

public enum IndexNowOutcome
{
    /// <summary>Status 200 or 202.</summary>
    Accepted,

    /// <summary>Status 429.</summary>
    RetryLater,

    /// <summary>Status 403 or 422: the key file is wrong.</summary>
    KeyRejected,

    /// <summary>Any other status or a transport failure.</summary>
    Failed,

    /// <summary>IndexNow is not enabled; nothing was sent.</summary>
    Disabled,
}
