namespace VirtualEconomyIndex.Domain.Accounts;

/// <summary>Values of the <c>AlertState</c> column, stored by name (data model section 0).</summary>
public enum AlertState
{
    Active,
    Triggered,
    CoolingDown,
    Paused,
    ChannelFailed,
}
